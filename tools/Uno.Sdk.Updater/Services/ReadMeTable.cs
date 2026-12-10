#nullable enable
using System.Text;
using System.Text.RegularExpressions;
using Uno.Sdk.Models;

namespace Uno.Sdk.Services;

/// <summary>
/// Writes the "MSBuild Property | Default Version" table of the Uno.Sdk ReadMe from the
/// <see cref="ManifestGroup.VersionProperty"/> of each group, so a property added to the Uno.Sdk
/// shows up in the ReadMe without editing the template.
/// </summary>
internal static class ReadMeTable
{
    public const string StartMarker = "<!-- VersionProperties:Start -->";
    public const string EndMarker = "<!-- VersionProperties:End -->";

    // An MSBuild property name. \z, not $: $ also matches before a trailing newline.
    private static readonly Regex PropertyName = new(@"^[A-Za-z_][A-Za-z0-9_]*\z", RegexOptions.CultureInvariant);

    /// <summary>
    /// Replaces the table between <see cref="StartMarker"/> and <see cref="EndMarker"/>, which must
    /// each appear once, in that order. When no group has a valid version property (an
    /// Uno.Sdk.Private that predates the field), the ReadMe is returned unchanged: the hand-written
    /// table in the template is then kept.
    /// </summary>
    /// <exception cref="InvalidOperationException">The markers are missing, repeated or out of order.</exception>
    public static string ReplaceVersionPropertiesTable(string readMe, IEnumerable<ManifestGroup> manifest)
    {
        // Checked even when the table is kept, so a broken template fails before an SDK with the field ships.
        var (start, end) = FindMarkers(readMe);

        var groups = manifest.ToList();
        var propertyGroups = groups.Where(HasValidVersionProperty).ToList();
        if (propertyGroups.Count == 0)
        {
            return readMe;
        }

        var newLine = readMe.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        // Blank lines around the table: it must not touch the HTML comments to render as a table.
        var table = new StringBuilder()
            .Append(newLine)
            .Append(newLine)
            .Append("| MSBuild Property | Default Version |").Append(newLine)
            .Append("|----------------|:---------------:|").Append(newLine);

        // UnoVersion comes from the Uno.Sdk version itself, not from a property (first footnote).
        if (groups.FirstOrDefault(g => g.Group == "Core") is { } core)
        {
            table.Append("| UnoVersion* | ").Append(core.Version).Append(" |").Append(newLine);
        }

        // A property can drive several groups (MauiVersion); list it once, with its first group.
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var group in propertyGroups)
        {
            if (!seen.Add(group.VersionProperty!))
            {
                continue;
            }

            // "**": the version differs for some target framework (second footnote).
            var mark = group.VersionOverride is { Count: > 0 } ? "**" : string.Empty;
            table.Append("| ").Append(group.VersionProperty).Append(mark).Append(" | ").Append(group.Version).Append(" |").Append(newLine);
        }

        table.Append(newLine);

        return readMe[..(start + StartMarker.Length)] + table + readMe[end..];
    }

    private static (int Start, int End) FindMarkers(string readMe)
    {
        var start = readMe.IndexOf(StartMarker, StringComparison.Ordinal);
        var end = readMe.IndexOf(EndMarker, StringComparison.Ordinal);

        if (start < 0 || end < 0
            || readMe.IndexOf(StartMarker, start + StartMarker.Length, StringComparison.Ordinal) >= 0
            || readMe.IndexOf(EndMarker, end + EndMarker.Length, StringComparison.Ordinal) >= 0
            || end < start)
        {
            throw new InvalidOperationException(
                $"The Uno.Sdk ReadMe template must contain '{StartMarker}' once, followed by '{EndMarker}' once.");
        }

        return (start, end);
    }

    // The name goes into a Markdown table that other tools parse: anything but a property name is left out.
    private static bool HasValidVersionProperty(ManifestGroup group)
    {
        if (string.IsNullOrWhiteSpace(group.VersionProperty))
        {
            return false;
        }

        if (!PropertyName.IsMatch(group.VersionProperty))
        {
            Console.WriteLine($"Warning: group '{group.Group}' has the versionProperty '{group.VersionProperty}', which isn't an MSBuild property name. It's left out of the ReadMe table.");
            return false;
        }

        return true;
    }
}
