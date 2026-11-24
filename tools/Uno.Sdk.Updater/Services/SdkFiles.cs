#nullable enable
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Uno.Sdk.Models;
using Uno.Sdk.Updater.Utils;

namespace Uno.Sdk.Services;

/// <summary>
/// Builds the files the updater derives from src/Uno.Sdk/packages.json, and checks that the
/// committed copies still match it.
/// </summary>
/// <remarks>
/// <para>
/// Besides packages.json, the updater writes the Uno.Sdk ReadMe (property table, versions and an
/// embedded copy of packages.json), Uno.Sdk.Updater.props (the Uno.Sdk.Private version) and
/// Uno.Sdk.Updater.targets (the versions the templates use). They all come from
/// <see cref="Regenerate"/>, which the updater calls once packages.json is written and which
/// <c>--regenerate</c> calls offline; <see cref="FindDrift"/> (<c>--verify</c>, in CI) builds the same
/// files the same way, so a hand edit or a partial update fails the check instead of shipping.
/// </para>
/// <para>
/// The inputs are packages.json, the ReadMe template (tools/Uno.Sdk.Updater/ReadMe.md, also when
/// the downloaded Uno.Sdk.Private ships a ReadMe) and the package tags. SdkVersion is the Core
/// group version, which the updater sets to the Uno.Sdk.Private version it downloaded (unless an
/// exclude file lists Core). The tags come from the Uno.Sdk.Private nuspec, which only the updater
/// has: the offline modes take them from the committed props (<see cref="ReadCommittedPackageTags"/>),
/// so <c>--verify</c> doesn't check them.
/// </para>
/// </remarks>
internal static class SdkFiles
{
    public const string SdkPackageId = "Uno.Sdk.Private";
    public const string PackagesJsonFileName = "packages.json";
    public const string ReadMeFileName = "ReadMe.md";
    public const string UpdaterPropsFileName = "Uno.Sdk.Updater.props";
    public const string UpdaterTargetsFileName = "Uno.Sdk.Updater.targets";

    /// <summary>
    /// Where packages.json is in the Uno.Sdk package. The updater reads it from the same path in
    /// Uno.Sdk.Private.
    /// </summary>
    public const string PackagesJsonPackagePath = "targets/netstandard2.0/packages.json";

    /// <summary>
    /// How the updater writes packages.json: indented, and without null fields, so a group without a
    /// version property gets no "versionProperty" key.
    /// </summary>
    public static readonly JsonSerializerOptions ManifestWriteOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>
    /// The ReadMe: version property table, $Group$ placeholders and the embedded packages.json.
    /// </summary>
    public static string BuildReadMe(string template, string manifestJson)
    {
        var manifest = ParseManifest(manifestJson);

        var readMe = ReadMeTable.ReplaceVersionPropertiesTable(template, manifest);

        // Plain string replacements: the values are data, never patterns or "$" substitutions.
        foreach (var group in manifest)
        {
            readMe = readMe.Replace($"${group.Group}$", group.Version, StringComparison.Ordinal);
        }

        return readMe.Replace("$PackagesJson$", manifestJson, StringComparison.Ordinal);
    }

    /// <summary>
    /// Uno.Sdk.Updater.targets: only the versions that Uno.Templates.csproj writes into the templates.
    /// </summary>
    public static string BuildUpdaterTargets(IEnumerable<ManifestGroup> manifest)
    {
        var props = new Dictionary<string, string>
        {
            { "UnoWasmBootstrapVersionNet10", GetManifestGroupVersionOverride(manifest, "WasmBootstrap", "net10.0") },
            { "UnoWasmBootstrapVersionNet11", GetManifestGroupVersionOverride(manifest, "WasmBootstrap", "net11.0") },
            // The Aspire AppHost isn't an Uno.Sdk project: its Uno.Extensions package gets this version from the template.
            { "UnoExtensionsVersion", manifest.FirstOrDefault(x => x.Group == "Extensions")?.Version
                ?? throw new InvalidOperationException($"packages.json has no Extensions group ({UpdaterTargetsFileName} needs it).") },
        };

        return CreateMSBuildFile(props);
    }

    /// <summary>
    /// Uno.Sdk.Updater.props: the Uno.Sdk.Private version and the files packed in the Uno.Sdk.
    /// </summary>
    public static string BuildSdkProps(string tags, string sdkVersion)
    {
        var props = new Dictionary<string, string>
        {
            { "PackageTags", tags },
            { "SdkPackageId", SdkPackageId },
            { "SdkVersion", sdkVersion },
            { "PackageReadmeFile", ReadMeFileName }
        };

        var readMe = new MsBuildItem(ReadMeFileName, new Dictionary<string, string>
        {
            { "Pack", bool.TrueString },
            { "PackagePath", ReadMeFileName }
        });

        var packagesJson = new MsBuildItem(PackagesJsonFileName, new Dictionary<string, string>
        {
            { "Pack", bool.TrueString },
            { "PackagePath", PackagesJsonPackagePath }
        });

        return CreateMSBuildFile(props, readMe, packagesJson);
    }

    /// <summary>
    /// The PackageTags of the committed Uno.Sdk.Updater.props: the tags input of the offline modes.
    /// </summary>
    public static string ReadCommittedPackageTags(string unoSdkDirectory)
    {
        var propsPath = Path.Join(unoSdkDirectory, UpdaterPropsFileName);
        return File.Exists(propsPath)
            ? Regex.Match(File.ReadAllText(propsPath), "<PackageTags>(.*?)</PackageTags>").Groups[1].Value
            : string.Empty;
    }

    /// <summary>
    /// Compares the committed ReadMe, props and targets with what packages.json produces.
    /// Returns one entry per file that differs; empty when everything is in sync.
    /// </summary>
    /// <param name="unoSdkDirectory">src/Uno.Sdk (packages.json, ReadMe.md, Uno.Sdk.Updater.props).</param>
    /// <param name="templatesSourceDirectory">src (Uno.Sdk.Updater.targets).</param>
    /// <param name="readMeTemplatePath">tools/Uno.Sdk.Updater/ReadMe.md.</param>
    /// <param name="packageTags">The Uno.Sdk.Private nuspec tags; offline, <see cref="ReadCommittedPackageTags"/>.</param>
    public static IReadOnlyList<FileDrift> FindDrift(string unoSdkDirectory, string templatesSourceDirectory, string readMeTemplatePath, string packageTags)
    {
        var drift = new List<FileDrift>();

        foreach (var (path, expected, what) in BuildExpectedFiles(unoSdkDirectory, templatesSourceDirectory, readMeTemplatePath, packageTags))
        {
            if (Compare(path, expected, what) is { } fileDrift)
            {
                drift.Add(fileDrift);
            }
        }

        return drift;
    }

    /// <summary>
    /// Writes the ReadMe, props and targets from packages.json (no download) when they differ.
    /// Returns the files written. Nothing is written when one of them can't be built.
    /// </summary>
    /// <param name="packageTags">The Uno.Sdk.Private nuspec tags; offline, <see cref="ReadCommittedPackageTags"/>.</param>
    public static IReadOnlyList<string> Regenerate(string unoSdkDirectory, string templatesSourceDirectory, string readMeTemplatePath, string packageTags)
    {
        var written = new List<string>();

        foreach (var (path, expected, what) in BuildExpectedFiles(unoSdkDirectory, templatesSourceDirectory, readMeTemplatePath, packageTags))
        {
            if (Compare(path, expected, what) is not null)
            {
                File.WriteAllText(path, expected, Encoding.UTF8);
                written.Add(path);
            }
        }

        return written;
    }

    public static string GetManifestGroupVersionOverride(IEnumerable<ManifestGroup> manifest, string groupId, string overrideKey)
    {
        var group = manifest.FirstOrDefault(x => x.Group == groupId)
            ?? throw new InvalidOperationException($"packages.json has no {groupId} group ({UpdaterTargetsFileName} needs it).");

        if (group.VersionOverride is null || !group.VersionOverride.TryGetValue(overrideKey, out var version))
        {
            throw new InvalidOperationException($"The {groupId} group of packages.json has no versionOverride for {overrideKey} ({UpdaterTargetsFileName} needs it).");
        }

        return version;
    }

    public static string CreateMSBuildFile(IDictionary<string, string> props, params MsBuildItem[] items)
    {
        var builder = new StringBuilder();
        builder.AppendLine("<Project>");
        builder.AppendLine("  <!-- This file is generated by the Uno.Sdk.Updater. Do not make manual changes. -->");
        builder.AppendLine("  <PropertyGroup>");

        foreach ((var key, var value) in props)
        {
            builder.AppendLine($"    <{key}>{value}</{key}>");
        }

        builder.AppendLine("  </PropertyGroup>");

        if (items.Length != 0)
        {
            builder.AppendLine();
            builder.AppendLine("  <ItemGroup>");
            foreach (var item in items)
            {
                builder.AppendLine($"    {item.ToXml()}");
            }
            builder.AppendLine("  </ItemGroup>");
        }
        builder.AppendLine("</Project>");
        return builder.ToString();
    }

    // Built in full before anything is compared or written, so a manifest that can't produce one of
    // the files fails without writing the others.
    private static List<(string Path, string Expected, string What)> BuildExpectedFiles(string unoSdkDirectory, string templatesSourceDirectory, string readMeTemplatePath, string packageTags)
    {
        var manifestJson = File.ReadAllText(Path.Join(unoSdkDirectory, PackagesJsonFileName));
        var manifest = ParseManifest(manifestJson);

        var core = manifest.FirstOrDefault(g => g.Group == "Core")
            ?? throw new InvalidOperationException("packages.json has no Core group.");

        return
        [
            (Path.Join(unoSdkDirectory, ReadMeFileName),
                BuildReadMe(File.ReadAllText(readMeTemplatePath), manifestJson),
                "property table, versions and embedded packages.json"),
            (Path.Join(unoSdkDirectory, UpdaterPropsFileName),
                BuildSdkProps(packageTags, core.Version),
                "SdkVersion must be the Core version"),
            (Path.Join(templatesSourceDirectory, UpdaterTargetsFileName),
                BuildUpdaterTargets(manifest),
                "WasmBootstrap and Extensions versions"),
        ];
    }

    private static FileDrift? Compare(string path, string expected, string what)
    {
        if (!File.Exists(path))
        {
            return new FileDrift(path, what, Line: 0, Expected: null, Actual: null);
        }

        var expectedLines = Normalize(expected).Split('\n');
        var actualLines = Normalize(File.ReadAllText(path)).Split('\n');

        for (var i = 0; i < Math.Max(expectedLines.Length, actualLines.Length); i++)
        {
            var expectedLine = i < expectedLines.Length ? expectedLines[i] : null;
            var actualLine = i < actualLines.Length ? actualLines[i] : null;

            if (expectedLine != actualLine)
            {
                return new FileDrift(path, what, i + 1, expectedLine, actualLine);
            }
        }

        return null;
    }

    private static List<ManifestGroup> ParseManifest(string manifestJson)
        => JsonSerializer.Deserialize<List<ManifestGroup>>(manifestJson.TrimStart('\uFEFF'))
            ?? throw new InvalidOperationException("Unable to parse packages.json.");

    // Line endings and a byte-order mark depend on the platform and git settings, not on the content.
    private static string Normalize(string text)
        => text.TrimStart('\uFEFF').Replace("\r\n", "\n");
}

/// <summary>
/// A generated file that doesn't match packages.json, and its first differing line.
/// </summary>
/// <param name="Line">1-based; 0 when the file is missing.</param>
/// <param name="Expected">The line packages.json produces; null past the end of the expected text.</param>
/// <param name="Actual">The committed line; null past the end of the file, or when it's missing.</param>
internal sealed record FileDrift(string Path, string What, int Line, string? Expected, string? Actual)
{
    private const int MaxExcerptLength = 160;

    public bool IsMissing => Line == 0;

    /// <summary>
    /// The lines to print: a readable report, plus a GitHub Actions error annotation on that file
    /// and line when <paramref name="gitHubActions"/> is set.
    /// </summary>
    /// <param name="repoRoot">The paths are printed relative to it, with forward slashes.</param>
    public IEnumerable<string> Describe(string repoRoot, bool gitHubActions)
    {
        var file = System.IO.Path.GetRelativePath(repoRoot, Path).Replace('\\', '/');

        if (IsMissing)
        {
            var missing = $"{file} is missing ({What}).";
            yield return missing;
            if (gitHubActions)
            {
                yield return WorkflowCommand.Error(missing, file);
            }

            yield break;
        }

        var column = FirstDifference(Expected ?? string.Empty, Actual ?? string.Empty);
        var expected = Excerpt(Expected, column);
        var actual = Excerpt(Actual, column);

        yield return $"{file}:{Line}: doesn't match packages.json ({What}).";
        yield return $"  expected: {expected}";
        yield return $"  actual:   {actual}";

        if (gitHubActions)
        {
            yield return WorkflowCommand.Error($"{file} doesn't match packages.json ({What}). Line {Line} is: {actual} | expected: {expected}", file, Line);
        }
    }

    private static int FirstDifference(string a, string b)
    {
        var length = Math.Min(a.Length, b.Length);
        for (var i = 0; i < length; i++)
        {
            if (a[i] != b[i])
            {
                return i;
            }
        }

        return length;
    }

    // Long lines (the ReadMe intro, the embedded JSON) are cut around the first difference.
    private static string Excerpt(string? line, int column)
    {
        if (line is null)
        {
            return "(end of file)";
        }

        if (line.Length <= MaxExcerptLength)
        {
            return line;
        }

        var start = Math.Clamp(column - (MaxExcerptLength / 4), 0, line.Length - MaxExcerptLength);
        return (start > 0 ? "..." : string.Empty)
            + line.Substring(start, MaxExcerptLength)
            + (start + MaxExcerptLength < line.Length ? "..." : string.Empty);
    }
}
