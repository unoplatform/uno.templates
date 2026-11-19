using Microsoft.VisualStudio.TestTools.UnitTesting;
using Uno.Sdk.Models;
using Uno.Sdk.Services;
using Uno.Sdk.Updater;

namespace Uno.Sdk.Updater.Tests;

[TestClass]
public class ReadMeTableTests
{
    private const string Template = """
        # Uno.Sdk

        Intro.

        <!-- VersionProperties:Start -->
        <!-- comment -->

        | MSBuild Property | Default Version |
        |----------------|:---------------:|
        | UnoVersion* | $Core$ |
        | PrismVersion | $Prism$ |

        <!-- VersionProperties:End -->

        \* footnote
        """;

    private static readonly ManifestGroup[] Manifest =
    [
        new("Core", "7.1.0-dev.500", ["Uno.WinUI"]),
        new("CSharpMarkup", "7.0.1", ["Uno.WinUI.Markup"], VersionProperty: "UnoCSharpMarkupVersion"),
        new("WasmBootstrap", "10.0.98", ["Uno.Wasm.Bootstrap"], new() { ["net11.0"] = "11.1.0-dev.5" }, "UnoWasmBootstrapVersion"),
        new("Maui", "10.0.120", ["Microsoft.Maui.Controls"], VersionProperty: "MauiVersion"),
        new("MauiCompatibility", "10.0.120", ["Microsoft.Maui.Controls.Compatibility"], VersionProperty: "MauiVersion"),
        new("NoProperty", "1.0.0", ["Some.Package"]),
    ];

    [TestMethod]
    public void Table_IsWrittenFromTheVersionProperties()
    {
        var readMe = ReadMeTable.ReplaceVersionPropertiesTable(Template, Manifest);

        StringAssert.Contains(readMe, "| UnoVersion* | 7.1.0-dev.500 |");
        StringAssert.Contains(readMe, "| UnoCSharpMarkupVersion | 7.0.1 |");
        StringAssert.Contains(readMe, "| UnoWasmBootstrapVersion** | 10.0.98 |", "A group with a versionOverride gets the ** footnote.");
        Assert.AreEqual(1, CountOf(readMe, "| MauiVersion |"), "A property that drives two groups is listed once.");
        Assert.IsFalse(readMe.Contains("PrismVersion"), "Rows of the template are replaced.");
        Assert.IsFalse(readMe.Contains("Some.Package"));
    }

    /// <summary>
    /// The whole table, which other tools parse: header, then UnoVersion* first, wherever Core is
    /// in the manifest, then one "| Name[*|**] | Version |" row per property in manifest order.
    /// </summary>
    [TestMethod]
    public void GeneratedTable_HasTheExpectedLayout()
    {
        var coreLast = Manifest.Skip(1).Append(Manifest[0]);

        var readMe = ReadMeTable.ReplaceVersionPropertiesTable(Template, coreLast).Replace("\r\n", "\n");

        var start = readMe.IndexOf(ReadMeTable.StartMarker, StringComparison.Ordinal);
        var end = readMe.IndexOf(ReadMeTable.EndMarker, StringComparison.Ordinal) + ReadMeTable.EndMarker.Length;
        Assert.AreEqual(
            """
            <!-- VersionProperties:Start -->

            | MSBuild Property | Default Version |
            |----------------|:---------------:|
            | UnoVersion* | 7.1.0-dev.500 |
            | UnoCSharpMarkupVersion | 7.0.1 |
            | UnoWasmBootstrapVersion** | 10.0.98 |
            | MauiVersion | 10.0.120 |

            <!-- VersionProperties:End -->
            """.Replace("\r\n", "\n"),
            readMe[start..end]);
    }

    [TestMethod]
    public void TextOutsideTheMarkers_IsKept()
    {
        var readMe = ReadMeTable.ReplaceVersionPropertiesTable(Template, Manifest);

        StringAssert.StartsWith(readMe, "# Uno.Sdk");
        StringAssert.Contains(readMe, "Intro.");
        StringAssert.Contains(readMe, ReadMeTable.StartMarker);
        StringAssert.Contains(readMe, ReadMeTable.EndMarker);
        StringAssert.Contains(readMe, "\\* footnote");
    }

    [TestMethod]
    public void Table_IsSurroundedByBlankLines()
    {
        var readMe = ReadMeTable.ReplaceVersionPropertiesTable(Template, Manifest).Replace("\r\n", "\n");

        StringAssert.Contains(readMe, ReadMeTable.StartMarker + "\n\n| MSBuild Property");
        StringAssert.Contains(readMe, " |\n\n" + ReadMeTable.EndMarker);
    }

    [TestMethod]
    public void OlderSdkWithoutTheField_KeepsTheTemplateTable()
    {
        var manifest = new[] { new ManifestGroup("Core", "7.0.29", ["Uno.WinUI"]) };

        Assert.AreEqual(Template, ReadMeTable.ReplaceVersionPropertiesTable(Template, manifest));
    }

    [TestMethod]
    [DataRow("Uno Version", DisplayName = "Space")]
    [DataRow("UnoVersion | 1.0 |", DisplayName = "Table cell")]
    [DataRow("UnoVersion\n", DisplayName = "Trailing newline")]
    [DataRow("1UnoVersion", DisplayName = "Leading digit")]
    [DataRow("$(UnoVersion)", DisplayName = "MSBuild expression")]
    public void InvalidVersionProperty_IsLeftOut(string property)
    {
        var manifest = Manifest.Append(new ManifestGroup("Bad", "6.6.6", ["Bad.Package"], VersionProperty: property));

        var readMe = ReadMeTable.ReplaceVersionPropertiesTable(Template, manifest);

        StringAssert.Contains(readMe, "| UnoCSharpMarkupVersion | 7.0.1 |");
        Assert.IsFalse(readMe.Contains("6.6.6"), "The group with an invalid name gets no row.");
    }

    [TestMethod]
    public void OnlyInvalidVersionProperties_KeepTheTemplateTable()
    {
        var manifest = new[]
        {
            new ManifestGroup("Core", "7.1.0-dev.500", ["Uno.WinUI"]),
            new ManifestGroup("Bad", "6.6.6", ["Bad.Package"], VersionProperty: "Not a name"),
        };

        Assert.AreEqual(Template, ReadMeTable.ReplaceVersionPropertiesTable(Template, manifest));
    }

    [TestMethod]
    [DataRow("# Uno.Sdk\n\n| MSBuild Property | Default Version |\n", DisplayName = "No markers")]
    [DataRow("<!-- VersionProperties:Start -->\n| a | b |\n", DisplayName = "No End marker")]
    [DataRow("| a | b |\n<!-- VersionProperties:End -->\n", DisplayName = "No Start marker")]
    [DataRow("<!-- VersionProperties:End -->\n| a | b |\n<!-- VersionProperties:Start -->\n", DisplayName = "End before Start")]
    [DataRow("<!-- VersionProperties:Start -->\n<!-- VersionProperties:Start -->\n<!-- VersionProperties:End -->\n", DisplayName = "Two Start markers")]
    [DataRow("<!-- VersionProperties:Start -->\n<!-- VersionProperties:End -->\n<!-- VersionProperties:End -->\n", DisplayName = "Two End markers")]
    public void BrokenMarkers_Throw(string readMe)
    {
        Assert.ThrowsException<InvalidOperationException>(() => ReadMeTable.ReplaceVersionPropertiesTable(readMe, Manifest));

        // Also with an SDK without the field, so a broken template fails before one ships.
        var olderSdk = new[] { new ManifestGroup("Core", "7.0.29", ["Uno.WinUI"]) };
        Assert.ThrowsException<InvalidOperationException>(() => ReadMeTable.ReplaceVersionPropertiesTable(readMe, olderSdk));
    }

    [TestMethod]
    public void RealTemplate_HasTheMarkers_AndItsCommentOutsideThem()
    {
        var template = File.ReadAllText(Path.Join(LocalFileSystem.UnoSdkUpdaterDirectory, SdkFiles.ReadMeFileName));

        var readMe = ReadMeTable.ReplaceVersionPropertiesTable(template, Manifest);

        StringAssert.Contains(readMe, "| UnoCSharpMarkupVersion | 7.0.1 |");
        Assert.IsFalse(readMe.Contains("$Prism$"));

        // The comment that explains the table sits above the Start marker, so the generated table keeps it.
        var beforeTable = template[..template.IndexOf(ReadMeTable.StartMarker, StringComparison.Ordinal)];
        StringAssert.StartsWith(readMe, beforeTable);
        StringAssert.Contains(beforeTable, "<!--");
    }

    private static int CountOf(string text, string value)
        => (text.Length - text.Replace(value, string.Empty).Length) / value.Length;
}
