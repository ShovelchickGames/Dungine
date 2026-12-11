// 261211_code
// 261211_documentation

namespace Dungine;

/// <summary>
/// Says what the window and the board are doing on the error stream, when the environment variable
/// <c>QOTD_DIAGNOSTICS</c> is set to anything; if it is a file path, the lines are also added to that file. For finding out why a board does not fit a window; off by default.
/// </summary>
internal static class BoardDiagnostics
{
    /// <summary>The environment variable that turns diagnostics on.</summary>
    private const string Variable = "QOTD_DIAGNOSTICS";

    /// <summary>The variable's value when the game started, or <see langword="null"/> if it was not set.</summary>
    private static readonly string? Setting = Environment.GetEnvironmentVariable(Variable) is { Length: > 0 } value ? value : null;

    /// <summary>Whether diagnostics are on, so a caller can skip building a line nobody will see.</summary>
    public static bool IsOn => Setting is not null;

    /// <summary>Writes a line, if diagnostics are on.</summary>
    /// <param name="message">What to say.</param>
    public static void Say(string message)
    {
        if (Setting is not { } setting)
            return;

        string line = $"[{DateTime.Now:HH:mm:ss.fff}] {message}";
        Console.Error.WriteLine(line);
        // A value that is a path is also a file to append to, for a run nobody watches.
        if (setting.Contains('/') || setting.Contains('\\'))
            File.AppendAllText(setting, line + Environment.NewLine);
    }
}
