using Microsoft.VisualStudio.TestTools.UnitTesting;
using Uno.Sdk.Services;
using Uno.Sdk.Updater;

namespace Uno.Sdk.Updater.Tests;

[TestClass]
public class SdkFilesTests
{
    private const string ManifestJson = """
        [
          { "group": "Core", "version": "7.1.0-dev.500", "packages": [ "Uno.WinUI" ] },
          { "group": "WasmBootstrap", "version": "10.0.98", "packages": [ "Uno.Wasm.Bootstrap" ], "versionOverride": { "net10.0": "10.1.1", "net11.0": "11.1.0-dev.5" }, "versionProperty": "UnoWasmBootstrapVersion" },
          { "group": "CSharpMarkup", "version": "7.0.1", "packages": [ "Uno.WinUI.Markup" ], "versionProperty": "UnoCSharpMarkupVersion" },
          { "group": "Extensions", "version": "8.1.0-dev.154", "packages": [ "Uno.Extensions.Aspire" ], "versionProperty": "UnoExtensionsVersion" }
        ]
        """;

    private const string Template = """
        # Uno.Sdk

        <!-- VersionProperties:Start -->

        | MSBuild Property | Default Version |
        |----------------|:---------------:|
        | UnoVersion* | $Core$ |

        <!-- VersionProperties:End -->

        Markup: $CSharpMarkup$

        ```json
        $PackagesJson$
        ```
        """;

    private const string CommittedTags = "uno platform";

    private string _root = null!;

    [TestInitialize]
    public void Setup()
    {
        _root = Path.Join(Path.GetTempPath(), "sdkfiles-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Join(_root, "src", "Uno.Sdk"));
        Directory.CreateDirectory(Path.Join(_root, "tools"));

        File.WriteAllText(Path.Join(UnoSdk, "packages.json"), ManifestJson);
        File.WriteAllText(TemplatePath, Template);
        SdkFiles.Regenerate(UnoSdk, Src, TemplatePath, CommittedTags);
    }

    [TestCleanup]
    public void Cleanup() => Directory.Delete(_root, recursive: true);

    private string Src => Path.Join(_root, "src");

    private string UnoSdk => Path.Join(_root, "src", "Uno.Sdk");

    private string TemplatePath => Path.Join(_root, "tools", "ReadMe.md");

    // What --verify does: the tags come from the committed props.
    private IReadOnlyList<FileDrift> FindDrift()
        => SdkFiles.FindDrift(UnoSdk, Src, TemplatePath, SdkFiles.ReadCommittedPackageTags(UnoSdk));

    [TestMethod]
    public void RegeneratedFiles_AreInSync()
    {
        Assert.AreEqual(0, FindDrift().Count);
    }

    [TestMethod]
    public void ReadMe_HasTheTableVersionsAndEmbeddedManifest()
    {
        var readMe = File.ReadAllText(Path.Join(UnoSdk, "ReadMe.md"));

        StringAssert.Contains(readMe, "| UnoCSharpMarkupVersion | 7.0.1 |");
        StringAssert.Contains(readMe, "Markup: 7.0.1");
        StringAssert.Contains(readMe, "\"versionProperty\": \"UnoCSharpMarkupVersion\"");
    }

    [TestMethod]
    public void ReadMe_ValuesAreInsertedLiterally()
    {
        // A Regex replacement would expand "$0" and "$&" into the placeholder itself.
        const string manifest = """[ { "group": "Core", "version": "1.0.0-$0", "packages": [ "Pkg.$&" ] } ]""";

        var readMe = SdkFiles.BuildReadMe(Template, manifest);

        StringAssert.Contains(readMe, "| UnoVersion* | 1.0.0-$0 |");
        StringAssert.Contains(readMe, "\"Pkg.$&\"");
    }

    [TestMethod]
    public void Targets_TakeTheWasmBootstrapOverrides()
    {
        var targets = File.ReadAllText(Path.Join(Src, "Uno.Sdk.Updater.targets"));

        StringAssert.Contains(targets, "<UnoWasmBootstrapVersionNet10>10.1.1</UnoWasmBootstrapVersionNet10>");
        StringAssert.Contains(targets, "<UnoWasmBootstrapVersionNet11>11.1.0-dev.5</UnoWasmBootstrapVersionNet11>");
    }

    [TestMethod]
    public void Targets_TakeTheExtensionsVersion()
    {
        var targets = File.ReadAllText(Path.Join(Src, "Uno.Sdk.Updater.targets"));

        StringAssert.Contains(targets, "<UnoExtensionsVersion>8.1.0-dev.154</UnoExtensionsVersion>");
    }

    [TestMethod]
    public void Props_HaveTheTagsAndTheCoreVersion()
    {
        var props = File.ReadAllText(Path.Join(UnoSdk, "Uno.Sdk.Updater.props"));

        StringAssert.Contains(props, "<PackageTags>uno platform</PackageTags>");
        StringAssert.Contains(props, "<SdkVersion>7.1.0-dev.500</SdkVersion>");
        StringAssert.Contains(props, "PackagePath=\"targets/netstandard2.0/packages.json\"");
    }

    /// <summary>
    /// The updater passes the tags of the Uno.Sdk.Private nuspec; --verify then reads them back from
    /// the props, so its output passes the check.
    /// </summary>
    [TestMethod]
    public void UpdaterTags_PassTheCheck()
    {
        var written = SdkFiles.Regenerate(UnoSdk, Src, TemplatePath, "uno platform winui");

        CollectionAssert.AreEqual(new[] { Path.Join(UnoSdk, "Uno.Sdk.Updater.props") }, written.ToArray());
        Assert.AreEqual("uno platform winui", SdkFiles.ReadCommittedPackageTags(UnoSdk));
        Assert.AreEqual(0, FindDrift().Count);
    }

    [TestMethod]
    [DataRow("ReadMe.md", "| UnoCSharpMarkupVersion | 7.0.1 |", "| UnoCSharpMarkupVersion | 9.9.9 |", DisplayName = "ReadMe table edited")]
    [DataRow("ReadMe.md", "\"version\": \"7.0.1\"", "\"version\": \"9.9.9\"", DisplayName = "ReadMe embedded manifest edited")]
    [DataRow("Uno.Sdk.Updater.props", "<SdkVersion>7.1.0-dev.500</SdkVersion>", "<SdkVersion>7.0.29</SdkVersion>", DisplayName = "Props SdkVersion not the Core version")]
    public void HandEdit_IsReported(string file, string from, string to)
    {
        var path = Path.Join(UnoSdk, file);
        File.WriteAllText(path, File.ReadAllText(path).Replace(from, to));

        var drift = FindDrift();

        Assert.AreEqual(1, drift.Count, string.Join(Environment.NewLine, drift));
        Assert.AreEqual(path, drift[0].Path);
        StringAssert.Contains(drift[0].Expected, from);
        StringAssert.Contains(drift[0].Actual, to);
    }

    [TestMethod]
    public void Drift_PointsAtTheFirstDifferentLine()
    {
        var path = Path.Join(UnoSdk, "ReadMe.md");
        var lines = File.ReadAllText(path).Replace("\r\n", "\n").Split('\n');
        var tableLine = Array.FindIndex(lines, l => l.StartsWith("| UnoCSharpMarkupVersion", StringComparison.Ordinal));
        File.WriteAllText(path, File.ReadAllText(path).Replace("| UnoCSharpMarkupVersion | 7.0.1 |", "| UnoCSharpMarkupVersion | 9.9.9 |"));

        var drift = FindDrift().Single();

        Assert.AreEqual(tableLine + 1, drift.Line);
        Assert.AreEqual("| UnoCSharpMarkupVersion | 7.0.1 |", drift.Expected);
        Assert.AreEqual("| UnoCSharpMarkupVersion | 9.9.9 |", drift.Actual);
    }

    [TestMethod]
    public void Drift_IsDescribedWithTheRepositoryPath()
    {
        var path = Path.Join(UnoSdk, "ReadMe.md");
        File.WriteAllText(path, File.ReadAllText(path).Replace("Markup: 7.0.1", "Markup: 9.9.9"));
        var drift = FindDrift().Single();

        var local = drift.Describe(_root, gitHubActions: false).ToList();
        var actions = drift.Describe(_root, gitHubActions: true).ToList();

        Assert.AreEqual($"src/Uno.Sdk/ReadMe.md:{drift.Line}: doesn't match packages.json ({drift.What}).", local[0]);
        Assert.AreEqual("  expected: Markup: 7.0.1", local[1]);
        Assert.AreEqual("  actual:   Markup: 9.9.9", local[2]);
        Assert.IsFalse(local.Any(l => l.StartsWith("::", StringComparison.Ordinal)), "No workflow command outside GitHub Actions.");
        StringAssert.StartsWith(actions[^1], $"::error file=src/Uno.Sdk/ReadMe.md,line={drift.Line}::src/Uno.Sdk/ReadMe.md doesn't match packages.json");
        StringAssert.EndsWith(actions[^1], "Line " + drift.Line + " is: Markup: 9.9.9 | expected: Markup: 7.0.1");
    }

    [TestMethod]
    public void TargetsEdit_IsReported()
    {
        var path = Path.Join(Src, "Uno.Sdk.Updater.targets");
        File.WriteAllText(path, File.ReadAllText(path).Replace("10.1.1", "9.0.0"));

        var drift = FindDrift();

        Assert.AreEqual(1, drift.Count);
        Assert.AreEqual(path, drift[0].Path);
    }

    [TestMethod]
    public void ManifestChangedWithoutRerunningTheUpdater_IsReported()
    {
        var path = Path.Join(UnoSdk, "packages.json");
        File.WriteAllText(path, File.ReadAllText(path).Replace("\"7.0.1\"", "\"7.0.3\""));

        var drift = FindDrift();

        Assert.IsTrue(drift.Any(d => d.Path == Path.Join(UnoSdk, "ReadMe.md")), string.Join(Environment.NewLine, drift));
    }

    [TestMethod]
    public void MissingFile_IsReported()
    {
        File.Delete(Path.Join(Src, "Uno.Sdk.Updater.targets"));

        var drift = FindDrift().Single();

        Assert.IsTrue(drift.IsMissing);
        Assert.AreEqual("src/Uno.Sdk.Updater.targets is missing (WasmBootstrap and Extensions versions).", drift.Describe(_root, gitHubActions: false).Single());
    }

    [TestMethod]
    [DataRow("\"net11.0\": \"11.1.0-dev.5\"", "\"net12.0\": \"12.0.0\"", "net11.0", DisplayName = "No net11.0 override")]
    [DataRow("\"group\": \"WasmBootstrap\"", "\"group\": \"Bootstrap\"", "no WasmBootstrap group", DisplayName = "No WasmBootstrap group")]
    [DataRow("\"group\": \"Core\"", "\"group\": \"Uno\"", "no Core group", DisplayName = "No Core group")]
    [DataRow("\"group\": \"Extensions\"", "\"group\": \"Extension\"", "no Extensions group", DisplayName = "No Extensions group")]
    public void ManifestTheFilesCantBeBuiltFrom_FailsClearly_AndWritesNothing(string from, string to, string message)
    {
        var manifestPath = Path.Join(UnoSdk, "packages.json");
        File.WriteAllText(manifestPath, File.ReadAllText(manifestPath).Replace(from, to));
        var readMePath = Path.Join(UnoSdk, "ReadMe.md");
        var readMe = File.ReadAllText(readMePath);

        StringAssert.Contains(Assert.ThrowsException<InvalidOperationException>(() => FindDrift()).Message, message);
        Assert.ThrowsException<InvalidOperationException>(() => SdkFiles.Regenerate(UnoSdk, Src, TemplatePath, CommittedTags));
        Assert.AreEqual(readMe, File.ReadAllText(readMePath), "The ReadMe is built first: it must not be written when the targets can't be.");
    }

    [TestMethod]
    public void LineEndingsAndByteOrderMark_AreNotDrift()
    {
        var path = Path.Join(UnoSdk, "ReadMe.md");
        File.WriteAllText(path, "\uFEFF" + File.ReadAllText(path).Replace("\r\n", "\n").Replace("\n", "\r\n"));

        Assert.AreEqual(0, FindDrift().Count);
    }

    /// <summary>
    /// The files committed in this repository: same check as the CI step.
    /// </summary>
    [TestMethod]
    public void CommittedFiles_AreInSync()
    {
        var drift = SdkFiles.FindDrift(
            LocalFileSystem.UnoSdkDirectory,
            LocalFileSystem.TemplatesSourceDirectory,
            Path.Join(LocalFileSystem.UnoSdkUpdaterDirectory, SdkFiles.ReadMeFileName),
            SdkFiles.ReadCommittedPackageTags(LocalFileSystem.UnoSdkDirectory));

        Assert.AreEqual(0, drift.Count, "Run: dotnet run --project tools/Uno.Sdk.Updater -- --regenerate" + Environment.NewLine + string.Join(Environment.NewLine, drift));
    }
}
