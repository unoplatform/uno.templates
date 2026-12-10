using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Uno.Sdk.Models;
using Uno.Sdk.Services;
using Uno.Sdk.Updater;
using Uno.Sdk.Updater.Config;
using Uno.Sdk.Updater.Utils;

const string UnoSdkPackageId = SdkFiles.SdkPackageId;

// The ReadMe template of the public Uno.Sdk: the updater and the offline modes both build the ReadMe from it.
var readMeTemplatePath = Path.Join(LocalFileSystem.UnoSdkUpdaterDirectory, SdkFiles.ReadMeFileName);

// Offline modes, no download: check (CI) or rewrite the files the updater derives from packages.json
// (ReadMe.md, Uno.Sdk.Updater.props, Uno.Sdk.Updater.targets). The package tags, which come from the
// Uno.Sdk.Private nuspec, are taken from the committed Uno.Sdk.Updater.props.
var verify = Cli.HasFlag("--verify");
if (verify || Cli.HasFlag("--regenerate"))
{
    var gitHubActions = WorkflowCommand.IsGitHubActions;
    const string RegenerateHint = "dotnet run --project tools/Uno.Sdk.Updater -- --regenerate";
    var repoRoot = Path.GetFullPath(Path.Join(LocalFileSystem.TemplatesSourceDirectory, ".."));

    try
    {
        var committedTags = SdkFiles.ReadCommittedPackageTags(LocalFileSystem.UnoSdkDirectory);

        if (!verify)
        {
            var written = SdkFiles.Regenerate(LocalFileSystem.UnoSdkDirectory, LocalFileSystem.TemplatesSourceDirectory, readMeTemplatePath, committedTags);
            Console.WriteLine(written.Count == 0
                ? "The Uno.Sdk files already match packages.json."
                : $"Rewrote: {string.Join(", ", written.Select(path => Path.GetRelativePath(repoRoot, path).Replace('\\', '/')))}");
            return;
        }

        var drift = SdkFiles.FindDrift(LocalFileSystem.UnoSdkDirectory, LocalFileSystem.TemplatesSourceDirectory, readMeTemplatePath, committedTags);
        if (drift.Count == 0)
        {
            Console.WriteLine("The Uno.Sdk files match packages.json.");
            return;
        }

        foreach (var line in drift.SelectMany(d => d.Describe(repoRoot, gitHubActions)))
        {
            Console.Error.WriteLine(line);
        }

        Console.Error.WriteLine("These files are written by the Uno.Sdk updater: don't edit them by hand. To rebuild them from packages.json, run:");
        Console.Error.WriteLine($"  {RegenerateHint}");
    }
    catch (Exception ex)
    {
        // A packages.json the files can't be built from (no Core or WasmBootstrap group, a missing
        // net10.0/net11.0 override, invalid JSON) or a broken ReadMe template.
        var message = $"Unable to {(verify ? "check" : "rebuild")} the Uno.Sdk files from packages.json: {ex.Message}";
        Console.Error.WriteLine(gitHubActions ? WorkflowCommand.Error(message) : message);
    }

    Environment.Exit(1);
}

Console.WriteLine("Starting the Uno.Sdk Updater");
Console.WriteLine($"Base Version: {UpdaterBuildContext.TemplateVersion}");
Console.WriteLine($"Minimum Search Version: {UpdaterBuildContext.MinVersion}");
Console.WriteLine($"Maximum Search Version: {UpdaterBuildContext.MaxVersion}");
WriteBreak();

// Minimal CLI parsing for --exclude-file
ExcludeConfig.ExcludeFilePath = Cli.GetArgValue("--exclude-file");

using var client = new NuGetApiClient();

Console.WriteLine($"Getting Package Versions for: {UnoSdkPackageId}");
var versions = await client.GetPackageVersions(UnoSdkPackageId);

versions = versions.Where(x => x > UpdaterBuildContext.MinVersion && x < UpdaterBuildContext.MaxVersion);

if (!versions.Any())
{
    Console.Error.WriteLine("No Uno Version was found.");

    // Ensure that we do not return a success exit code.
    throw new InvalidOperationException("No Uno Version was found.");
}

var unoVersion = versions.OrderByDescending(x => x).First();
client.UnoVersion = unoVersion;

Console.WriteLine($"Found Uno Version: {unoVersion}");
Console.WriteLine($"Downloading {UnoSdkPackageId}");
using var sdkPackage = await client.DownloadPackageAsync(UnoSdkPackageId, unoVersion);
using var sdkZip = new ZipArchive(sdkPackage);

WriteBreak();

// The package tags, for Uno.Sdk.Updater.props.
var nuspecEntry = sdkZip.Entries.FirstOrDefault(e => !e.FullName.Contains('/') && e.FullName.EndsWith(".nuspec", StringComparison.OrdinalIgnoreCase))
    ?? throw new InvalidOperationException($"{UnoSdkPackageId} {unoVersion} has no .nuspec.");
Console.WriteLine($"Extracting NuSpec Metadata from {nuspecEntry.FullName}");
string packageTags;
using (var nuspecStream = nuspecEntry.Open())
{
    packageTags = NuGet.Packaging.Manifest.ReadFrom(nuspecStream, false).Metadata.Tags ?? string.Empty;
}

// Uno.Sdk.Updater.props packs the public packages.json at this same path: if Uno.Sdk.Private moves it,
// SdkFiles.PackagesJsonPackagePath has to move with it, so a moved file fails here.
var manifestEntry = sdkZip.GetEntry(SdkFiles.PackagesJsonPackagePath);
if (manifestEntry is null)
{
    var found = sdkZip.Entries
        .Where(e => e.Name.Equals(SdkFiles.PackagesJsonFileName, StringComparison.OrdinalIgnoreCase))
        .Select(e => e.FullName)
        .DefaultIfEmpty("none");
    throw new InvalidOperationException(
        $"{UnoSdkPackageId} {unoVersion} has no {SdkFiles.PackagesJsonPackagePath} (packages.json found: {string.Join(", ", found)}).");
}

Console.WriteLine($"Evaluating {manifestEntry.FullName}");
IEnumerable<ManifestGroup> inputManifest;
using (var packageStream = manifestEntry.Open())
{
    inputManifest = await JsonSerializer.DeserializeAsync<IEnumerable<ManifestGroup>>(packageStream)
        ?? throw new InvalidOperationException("Unable to parse the packages.json from the Sdk.");
}

var packagesJsonPath = Path.Combine(LocalFileSystem.UnoSdkDirectory, SdkFiles.PackagesJsonFileName);
inputManifest = unoVersion.IsPreview
? MergeLocalOverridesOnly(inputManifest, packagesJsonPath)  // keep only local VersionOverride entries
: MergeLocalManifest(inputManifest, packagesJsonPath);      // full merge as before

var manifest = new List<ManifestGroup>();
foreach (var group in inputManifest)
{
    var updated = await UpdateGroup(group, unoVersion, client);
    manifest.Add(updated);
}

var wroteChanges = false;
WriteIfDifferent(packagesJsonPath, JsonSerializer.Serialize(manifest, SdkFiles.ManifestWriteOptions), ref wroteChanges);

WriteBreak();

// The ReadMe, Uno.Sdk.Updater.props and Uno.Sdk.Updater.targets come from the packages.json just written,
// through the same code that --verify runs in CI, so the two can't disagree.
Console.WriteLine("Writing the ReadMe, Uno.Sdk.Updater.props and Uno.Sdk.Updater.targets from packages.json");
foreach (var file in SdkFiles.Regenerate(LocalFileSystem.UnoSdkDirectory, LocalFileSystem.TemplatesSourceDirectory, readMeTemplatePath, packageTags))
{
    Console.WriteLine($"File '{file}' updated");
    wroteChanges = true;
}

if (wroteChanges)
{
    Console.WriteLine("Uno.Sdk has been updated.");
}
else
{
    Console.WriteLine("No changes were made to the Uno.Sdk.");
}

Console.WriteLine("Finished Uno.Sdk update.");

static IEnumerable<ManifestGroup> MergeLocalManifest(IEnumerable<ManifestGroup> sdkManifest, string packagesJsonPath)
    => ManifestMerge.MergeLocalManifest(sdkManifest, ReadLocalManifest(packagesJsonPath));

// Keep local versions as baseline. Only ensure local VersionOverride are present,
// and bring in any brand-new groups that exist in the SDK manifest.
static IEnumerable<ManifestGroup> MergeLocalOverridesOnly(IEnumerable<ManifestGroup> sdkManifest, string packagesJsonPath)
    => ManifestMerge.MergeLocalOverridesOnly(sdkManifest, ReadLocalManifest(packagesJsonPath));

static IEnumerable<ManifestGroup> ReadLocalManifest(string packagesJsonPath)
    => JsonSerializer.Deserialize<IEnumerable<ManifestGroup>>(File.ReadAllText(packagesJsonPath))
        ?? throw new InvalidOperationException($"Unable to parse local packages.json at '{packagesJsonPath}'.");

static void WriteIfDifferent(string filePath, string content, ref bool didWriteChanges)
{
    if (!File.Exists(filePath) || !File.ReadAllText(filePath).Equals(content))
    {
        File.WriteAllText(filePath, content, Encoding.UTF8);
        didWriteChanges = true;
        Console.WriteLine($"File '{filePath}' updated");
    }
    else
    {
        Console.WriteLine($"File '{filePath}' skipped. Already up to date.");
    }
}

static async Task<ManifestGroup> UpdateGroup(ManifestGroup group, NuGetVersion unoVersion, NuGetApiClient client)
{
    if (ExcludeConfig.Excluded.Contains(group.Group))
    {
        Console.WriteLine($"Skipping '{group.Group}' due to exclusion list.");
        return group;
    }

    if (group.Group == "Core")
    {
        Console.WriteLine($"Setting Core group to: {unoVersion.OriginalVersion}");
        return group with { Version = unoVersion };
    }
    // AndroidX packages, and both MAUI groups on release branches (see UpdatePolicy)
    else if (UpdatePolicy.IsHeldToAvoidJavaMisalignment(group, unoVersion.IsPreview))
    {
        Console.WriteLine($"Skipping '{group.Group}' to avoid Java misalignment.");
        return group;
    }

    var preview = unoVersion.IsPreview;

    string[] stableOnlyGroups = [
        "CoreLogging",
        "OSLogging",
        "WasmBootstrap"
    ];

    if (stableOnlyGroups.Any(x => x == group.Group))
    {
        preview = false;
    }
    else if (!group.Packages.Any(x => x.StartsWith("Uno.")))
    {
        preview = false;
    }

    var packageId = group.Packages.FirstOrDefault(x => x.Contains("WinUI", StringComparison.InvariantCultureIgnoreCase) && x.Contains("Uno", StringComparison.InvariantCultureIgnoreCase)) ??
        group.Packages.First();

    var noMajorUpgrade = UpdatePolicy.MajorUpgradeDisabledGroups.Any(x => x == group.Group);
    var version = await client.GetVersionAsync(packageId, preview, noMajorUpgrade, group.Version);

    if (string.IsNullOrEmpty(version))
    {
        Console.WriteLine($"Unable to find package {packageId} versions, skipping.");
        version = "0.0.0.0";
    }

    version = !string.IsNullOrEmpty(group.Version) && NuGetVersion.Parse(version).IsOlderThan(NuGetVersion.Parse(group.Version)) ? group.Version : version;
    var newGroup = group with { Version = version };

    if (group.Version != newGroup.Version)
    {
        Console.WriteLine($"Updated Group '{group.Group}' to version '{newGroup.Version}'.");
    }

    if (group.VersionOverride is not null && group.VersionOverride.Count != 0)
    {
        var updatedOverrides = new Dictionary<string, string>();
        foreach ((var key, var versionOverrideString) in group.VersionOverride)
        {
            if (!NuGetVersion.TryParse(versionOverrideString, out var versionOverride))
            {
                Console.WriteLine($"Could not parse version '{versionOverrideString}' for group '{group.Group}', package '{packageId}'.");
                continue;
            }

            // A target framework override stays on its .NET major (net10.0 -> 10.x): otherwise the net10.0 entries
            // move to the .NET 11 builds (Uno.Wasm.Bootstrap 11.x; MicrosoftLoggingConsole and Maui once .NET 11 ships).
            version = await client.GetVersionAsync(packageId, versionOverride.IsPreview, false, versionOverride.OriginalVersion, GetTargetFrameworkMajor(key));

            if (!NuGetVersion.TryParse(version, out var parsedVersion))
            {
                Console.WriteLine($"Could not parse version '{version}' for {group.Group}.");
                // Fall back to the local override as a safe default
                version = versionOverride.OriginalVersion;
            }
            else if (parsedVersion.IsOlderThan(versionOverride))
            {
                // Keep the local override (e.g., 10.0.0-preview) if the feed returns a lower version (e.g., 9.x).
                // A release candidate pin still moves to its release (11.0.0-rc.3 -> 11.0.0).
                version = versionOverride.OriginalVersion;
            }

            // Logged after the checks above, which can put the local override back
            if (version != versionOverrideString)
            {
                Console.WriteLine($"Updated Version Override for '{group.Group}' - '{key}' to '{version}'.");
            }

            updatedOverrides.Add(key, version);
        }

        newGroup = newGroup with { VersionOverride = updatedOverrides };
    }

    return newGroup;
}

// "net10.0" -> 10; null for keys that aren't a .NET target framework.
static int? GetTargetFrameworkMajor(string key)
{
    var match = Regex.Match(key, @"^net(\d+)\.\d+");
    return match.Success ? int.Parse(match.Groups[1].Value) : null;
}

static void WriteBreak()
{
    Console.WriteLine("----------------------------------------------------");
    Console.WriteLine();
}
