#nullable enable
using Uno.Sdk.Models;

namespace Uno.Sdk.Services;

/// <summary>
/// Merges the packages.json shipped in Uno.Sdk.Private (the SDK manifest) with the local one
/// in this repository before the groups are updated and written out.
/// </summary>
/// <remarks>
/// <see cref="ManifestGroup.VersionProperty"/> names the MSBuild property that the Uno.Sdk code
/// reads for a group, so it comes from the SDK manifest: the field is kept so the public manifest
/// and the ReadMe property table match Uno.Sdk.Private. In both modes, as soon as one SDK group
/// has the field, the SDK value is used for every group: a property the SDK renamed or dropped is
/// renamed or dropped here too, and a group that only exists locally loses its value. Only an SDK
/// manifest without the field at all (an Uno.Sdk.Private that predates it) keeps the local values.
/// </remarks>
internal static class ManifestMerge
{
    /// <summary>
    /// Release Uno: keeps every local group as is (versions included), except for its version
    /// property, and adds groups that only exist in the SDK manifest.
    /// </summary>
    public static IEnumerable<ManifestGroup> MergeLocalManifest(IEnumerable<ManifestGroup> sdkManifest, IEnumerable<ManifestGroup> localManifest)
    {
        var sdkGroups = sdkManifest.ToList();
        var mergedManifest = localManifest
            .Select(local => WithSdkVersionProperty(local, sdkGroups, StringComparer.Ordinal))
            .ToList();

        foreach (var group in sdkGroups)
        {
            if (mergedManifest.Any(x => x.Group == group.Group))
            {
                continue;
            }

            mergedManifest.Add(group);
        }

        return mergedManifest;
    }

    /// <summary>
    /// Preview Uno: keeps the version and the VersionOverride entries of every local group, so
    /// the SDK's version and overrides of a group that exists locally are not used (no downgrades).
    /// Takes the package list and the version property of those groups from the SDK, and adds
    /// groups that only exist in the SDK manifest as they are.
    /// </summary>
    public static IEnumerable<ManifestGroup> MergeLocalOverridesOnly(IEnumerable<ManifestGroup> sdkManifest, IEnumerable<ManifestGroup> localManifest)
    {
        var sdkGroups = sdkManifest.ToList();
        var local = localManifest.ToList();

        // Start from LOCAL manifest -> prevents downgrades of existing groups
        var map = local.ToDictionary(g => g.Group, g => g, StringComparer.OrdinalIgnoreCase);

        // Copies each local VersionOverride into a case-insensitive dictionary. The entries stay the
        // local ones: the map was built from the local manifest.
        foreach (var lg in local.Where(g => g.VersionOverride is { Count: > 0 }))
        {
            if (!map.TryGetValue(lg.Group, out var existing))
            {
                continue;
            }

            var merged = existing.VersionOverride is null
                ? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, string>(existing.VersionOverride, StringComparer.OrdinalIgnoreCase);

            foreach (var kv in lg.VersionOverride!)
            {
                merged[kv.Key] = kv.Value;
            }

            map[lg.Group] = existing with { VersionOverride = merged };
        }

        foreach (var sg in sdkGroups)
        {
            // New groups (in the SDK only) are added as is. For existing ones, the SDK owns which
            // packages belong to the group: a stale local list misses added packages (restore falls
            // back to nuget.org) and keeps moved ones (duplicate entries).
            map[sg.Group] = map.TryGetValue(sg.Group, out var existing)
                ? existing with { Packages = sg.Packages }
                : sg;
        }

        // After the loop, so groups that only exist locally get the SDK rule too.
        return map.Values
            .Select(group => WithSdkVersionProperty(group, sdkGroups, StringComparer.OrdinalIgnoreCase))
            .ToList();
    }

    private static ManifestGroup WithSdkVersionProperty(ManifestGroup group, IReadOnlyList<ManifestGroup> sdkGroups, StringComparer groupComparer)
    {
        // An SDK manifest without the field (older Uno.Sdk.Private) leaves the local value untouched.
        if (!sdkGroups.Any(HasVersionProperty))
        {
            return group;
        }

        // Otherwise the SDK value wins, including "none" for a group it has no property for or doesn't have.
        var sdk = sdkGroups.FirstOrDefault(g => groupComparer.Equals(g.Group, group.Group));
        var property = sdk is not null && HasVersionProperty(sdk) ? sdk.VersionProperty : null;

        return property == group.VersionProperty ? group : group with { VersionProperty = property };
    }

    private static bool HasVersionProperty(ManifestGroup group) => !string.IsNullOrWhiteSpace(group.VersionProperty);
}
