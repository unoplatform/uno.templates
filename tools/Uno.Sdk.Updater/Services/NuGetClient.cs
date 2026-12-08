#nullable enable
using System.Collections;
using System.Net.Http.Json;
using System.Xml;
using System.Xml.Linq;
using System.Xml.XPath;
using Uno.Sdk.Models;
using Uno.Sdk.Updater.Utils;

namespace Uno.Sdk.Services;

internal class NuGetApiClient(HttpMessageHandler? publicNuGetHandler = null) : IDisposable
{
    private const string UnoWinUIPackageId = "Uno.WinUI";
    private static PackageValidationRecord _validation = new ();
    private static Dictionary<string, IEnumerable<NuGetVersion>> _cachedVersions = [];

    private HttpClient PublicNuGetClient { get; } = new HttpClient(publicNuGetHandler ?? new HttpClientHandler())
    {
        BaseAddress = new Uri("https://api.nuget.org")
    };

    private HttpClient PrivateNuGetClient { get; } = new HttpClient
    {
        BaseAddress = new Uri("https://pkgs.dev.azure.com")
    };

    public NuGetVersion? UnoVersion { get; set; }

    public async Task<Stream> DownloadPackageAsync(string packageId, string version)
    {
        var downloadUrl = $"/uno-platform/1dd81cbd-cb35-41de-a570-b0df3571a196/_apis/packaging/feeds/e7ce08df-613a-41a3-8449-d42784dd45ce/nuget/packages/{packageId}/versions/{version}/content";
        using var response = await PrivateNuGetClient.GetAsync(downloadUrl);

        if (!response.IsSuccessStatusCode)
            return Stream.Null;

        using var tempStream = await response.Content.ReadAsStreamAsync();
        var memoryStream = new MemoryStream();
        await tempStream.CopyToAsync(memoryStream);

        return memoryStream;
    }

    internal record VersionsResponse(string[] Versions);

    public async Task<IEnumerable<NuGetVersion>> GetPackageVersions(string packageId, int? maxMajor = null)
    {
        var cacheKey = maxMajor is null ? packageId : $"{packageId}|{maxMajor}";
        if (_cachedVersions.TryGetValue(cacheKey, out var cachedVersions))
        {
            return cachedVersions;
        }

        var allVersions = new List<string>();
        var publicVersions = await GetPublicPackageVersions(packageId);
        allVersions.AddRange(publicVersions);

        if (!UnoVersion.HasValue || !UnoVersion.Value.IsPreview)
        {
            var privateVersions = await GetPrivatePackageVersions(packageId);
            allVersions.AddRange(privateVersions);
        }

        var output = new List<NuGetVersion>();
        foreach (var version in allVersions.Distinct())
        {
            // Newer majors are dropped before validation: in preview mode the validation loop below stops at
            // the first incompatible version, and the newest one is usually the next Uno major (a 7.0 build
            // on a 6.x line), which would hide every compatible version of the current major.
            if (NuGetVersion.TryParse(version, out var nugetVersion)
                && (maxMajor is null || nugetVersion.Version.Major <= maxMajor))
            {
                output.Add(nugetVersion);
            }
        }

        var latestVersions = output
            .GroupBy(x => GetGroupVersion(packageId, x))
            .Select(FilterGroup)
            .Select(g => g.OrderByDescending(x => x).First())
            .OrderByDescending(x => x)
            .ToArray();

        if (!RequiresValidation(packageId))
        {
            _cachedVersions[cacheKey] = latestVersions;
            return latestVersions;
        }

        var validatedOutput = new List<NuGetVersion>();
        Console.WriteLine($"Validating available versions for {packageId}...");
        foreach(var version in latestVersions)
        {
            if (await ValidatePackage(packageId, version))
            {
                validatedOutput.Add(version);
                continue;
            }
            else if (UnoVersion.HasValue && UnoVersion.Value.IsPreview)
            {
                break;
            }
        }

        _cachedVersions[cacheKey] = validatedOutput;
        return validatedOutput;
    }

    private static IGrouping<NuGetVersion, NuGetVersion> FilterGroup(IGrouping<NuGetVersion, NuGetVersion> group)
    {
        if (group.Any(x => !x.IsPreview))
            return new NuGetGrouping(group.Key, group.Where(x => !x.IsPreview).ToArray());

        return group;
    }

    private class NuGetGrouping(NuGetVersion key, IEnumerable<NuGetVersion> versions) : IGrouping<NuGetVersion, NuGetVersion>
    {
        public NuGetVersion Key => key;

        public IEnumerable<NuGetVersion> Versions => versions;

        public IEnumerator<NuGetVersion> GetEnumerator() => versions.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    private static NuGetVersion GetGroupVersion(string packageId, NuGetVersion packageVersion)
    {
        if (packageId.StartsWith("Uno", StringComparison.InvariantCultureIgnoreCase))
        {
            return NuGetVersion.Parse($"{packageVersion.Version.Major}.{packageVersion.Version.Minor}.0");
        }

        return NuGetVersion.Parse($"{packageVersion.Version.Major}.{packageVersion.Version.Minor}.{packageVersion.Version.Build}");
    }

    private bool RequiresValidation(string packageId) =>
        UnoVersion is not null && 
        packageId.Contains("Uno", StringComparison.InvariantCultureIgnoreCase) &&
        !packageId.StartsWith("Uno.Sdk", StringComparison.InvariantCultureIgnoreCase);

    // The source commit a package was built from (<repository commit="..."> in its nuspec on nuget.org),
    // or null when nuget.org doesn't have that version or its nuspec doesn't record a commit.
    internal async Task<string?> GetRepositoryCommitAsync(string packageId, string version)
    {
        var id = packageId.ToLowerInvariant();
        using var response = await PublicNuGetClient.GetAsync($"/v3-flatcontainer/{id}/{version.ToLowerInvariant()}/{id}.nuspec");
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        // Match by local name: nuspecs use different schema namespaces (SkiaSharp's is 2012/06).
        var nuspec = XDocument.Parse(await response.Content.ReadAsStringAsync());
        return nuspec.Descendants().FirstOrDefault(e => e.Name.LocalName == "repository")?.Attribute("commit")?.Value;
    }

    internal async Task<bool> ValidatePackage(string packageId, NuGetVersion version)
    {
        if (_validation.HasBeenChecked(packageId, version))
        {
            return _validation.IsValid(packageId, version);
        }

        var nuspecUrl = $"/v3-flatcontainer/{packageId.ToLowerInvariant()}/{version.OriginalVersion}/{packageId.ToLowerInvariant()}.nuspec";
        using var response = PublicNuGetClient.GetAsync(nuspecUrl).Result;
        if (!response.IsSuccessStatusCode)
        {
            // This could happen if the package we are checking is not publicly available.
            return true;
        }

        var packageResponse = await response.Content.ReadAsStringAsync();
        var xDocument = XDocument.Parse(packageResponse);

        // Define the namespace manager
        var namespaceManager = new XmlNamespaceManager(new NameTable());
        namespaceManager.AddNamespace("ns", "http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd");

        // Select dependency groups
        var dependencyGroups = xDocument.XPathSelectElements("//ns:dependencies/ns:group", namespaceManager);

        foreach (var group in dependencyGroups)
        {
            if (_validation.HasBeenChecked(packageId, version))
                continue;

            _validation.AddResult(packageId, version, await IsCompatibleWithUnoWinUI(group));
        }

        _validation.AddResult(packageId, version, true);
        return _validation.IsValid(packageId, version);
    }

    private async Task<bool> IsCompatibleWithUnoWinUI(XElement group)
    {
        var dependencies = group.Elements().Where(e => e.Name.LocalName == "dependency").ToList();
        var unoWinUIDependency = dependencies.FirstOrDefault(d => d.Attribute("id")?.Value == UnoWinUIPackageId);

        // We don't have a dependency on Uno.WinUI
        if (unoWinUIDependency is null)
        {
            var unoDependencies = dependencies.Where(x => x.Attribute("id")?.Value.Contains("Uno", StringComparison.InvariantCultureIgnoreCase) ?? false);

            // Check for Transitive Dependency
            foreach (var dependency in unoDependencies)
            {
                var packageId = dependency.Attribute("id")!.Value;
                var versionRange = dependency.Attribute("version")?.Value;
                if (!NuGetVersion.TryParseMinimumVersion(versionRange, out var version))
                {
                    Console.WriteLine($"Skipping validation of {packageId}: no usable lower bound in version range '{versionRange}'.");
                    continue;
                }

                if (!await ValidatePackage(packageId, version))
                {
                    return false;
                }
            }

            return true;
        }

        var unoWinUIVersionRange = unoWinUIDependency.Attribute("version")?.Value;
        if (!NuGetVersion.TryParse(unoWinUIVersionRange, out var unoWinUIVersion))
        {
            // A range such as "[7.0.0]" or "[7.0.0, 8.0.0)": compatible only when it contains the targeted Uno.WinUI.
            // Its lower bound alone is not enough, "[7.0.0]" rules out Uno 7.1.
            return UnoVersion is { } unoVersion &&
                unoWinUIVersionRange is not null &&
                global::NuGet.Versioning.VersionRange.TryParse(unoWinUIVersionRange, out var range) &&
                range.Satisfies(global::NuGet.Versioning.NuGetVersion.Parse(unoVersion.OriginalVersion));
        }

        if (!_validation.HasBeenChecked(UnoWinUIPackageId, unoWinUIVersion))
        {
            _validation.AddResult(UnoWinUIPackageId, unoWinUIVersion, UnoVersion >= unoWinUIVersion);
        }

        return _validation.IsValid(UnoWinUIPackageId, unoWinUIVersion);
    }

    private async Task<IEnumerable<string>> GetPrivatePackageVersions(string packageId)
    {
        try
        {
            var response = await PrivateNuGetClient.GetFromJsonAsync<VersionsResponse>($"/uno-platform/1dd81cbd-cb35-41de-a570-b0df3571a196/_packaging/e7ce08df-613a-41a3-8449-d42784dd45ce/nuget/v3/flat2/{packageId.ToLowerInvariant()}/index.json");
            return response?.Versions ?? [];
        }
        catch
        {
            return [];
        }
    }

    private async Task<IEnumerable<string>> GetPublicPackageVersions(string packageId)
    {
        try
        {
            var response = await PublicNuGetClient.GetFromJsonAsync<VersionsResponse>($"/v3-flatcontainer/{packageId.ToLowerInvariant()}/index.json");
            return response?.Versions ?? [];
        }
        catch
        {
            return [];
        }
    }

    public async Task<string> GetVersionAsync(string packageId, bool preview, bool majorUpgradeDisabled, string? minimumVersionString = null, int? maxMajor = null)
    {
        if (majorUpgradeDisabled && NuGetVersion.TryParse(minimumVersionString, out var pinnedVersion))
        {
            maxMajor = pinnedVersion.Version.Major;
        }

        var versions = await GetPackageVersions(packageId, maxMajor);


        // https://api.nuget.org/v3-flatcontainer/uno.extensions.hosting.winui/4.2.0-dev.137/uno.extensions.hosting.winui.nuspec
        if (!string.IsNullOrEmpty(minimumVersionString) && NuGetVersion.TryParse(minimumVersionString, out var minimumVersion))
        {
            versions = versions.Where(x => minimumVersion.Version <= x.Version);

            if (UnoVersion.HasValue && !UnoVersion.Value.IsPreview)
            {
                var maxVersion = NuGetVersion.Parse($"{minimumVersion.Version.Major}.{minimumVersion.Version.Minor + 1}.0");
                versions = versions.Where(x => x < maxVersion);
            }
        }

        if (preview && versions.Any(x => x.IsPreview))
        {
            versions = versions.Where(x => x.IsPreview);
        }
        else if (!preview && versions.Any(x => !x.IsPreview))
        {
            versions = versions.Where(x => !x.IsPreview);
        }

        if (!versions.Any())
        {
            return string.Empty;
        }

        return versions.OrderByDescending(x => x).First().OriginalVersion;
    }

    public void Dispose()
    {
        PublicNuGetClient.Dispose();
    }
}
