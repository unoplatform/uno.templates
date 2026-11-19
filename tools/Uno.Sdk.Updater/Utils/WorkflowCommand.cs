namespace Uno.Sdk.Updater.Utils;

/// <summary>
/// GitHub Actions workflow commands, which turn a log line into an annotation.
/// </summary>
internal static class WorkflowCommand
{
    public static bool IsGitHubActions
        => string.Equals(Environment.GetEnvironmentVariable("GITHUB_ACTIONS"), "true", StringComparison.OrdinalIgnoreCase);

    /// <summary>An error annotation, on a file and line when given.</summary>
    public static string Error(string message, string? file = null, int line = 0)
    {
        var properties = file is null ? string.Empty : $" file={EscapeProperty(file)}" + (line > 0 ? $",line={line}" : string.Empty);
        return $"::error{properties}::{EscapeData(message)}";
    }

    // https://github.com/actions/toolkit/blob/main/packages/core/src/command.ts
    private static string EscapeData(string value)
        => value.Replace("%", "%25").Replace("\r", "%0D").Replace("\n", "%0A");

    private static string EscapeProperty(string value)
        => EscapeData(value).Replace(":", "%3A").Replace(",", "%2C");
}
