// 261211_code
// 261211_documentation

using System.Text.Json;

namespace Dungine.Data;

/// <summary>
/// The choices a player makes while playing, kept in a small config file so they are remembered the next time
/// the game starts. The file lives in the player's own application-data folder, not beside the game, so it
/// survives updates and works the same on Windows and macOS.
/// </summary>
internal sealed class PlayerPreferences
{
    private const string FileName = "preferences.json";
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    private readonly string _path;

    /// <summary>Starts preferences that are saved to a file.</summary>
    /// <param name="path">The config file.</param>
    private PlayerPreferences(string path) => _path = path;

    /// <summary>
    /// For each triangle in the phase strip, whether the game moves on by itself when the player has nothing
    /// left to do in that phase. Every triangle is off until the player turns it on.
    /// </summary>
    public bool[] AutoAdvancePhase { get; private set; } = [];

    /// <summary>
    /// Whether the map editor has already asked the player if they want its tutorial. It asks once, the first time the editor
    /// opens, and the answer is not kept: the tutorial can always be opened again from the editor's HELP button.
    /// </summary>
    public bool MapEditorTutorialOffered { get; set; }

    /// <summary>The name of the dungeon graphics style the player chose in its Options window; <see langword="null"/> until they choose, when the game's own default decides.</summary>
    public string? DungeonStyle { get; set; }

    /// <summary>Finds the config file in the player's application-data folder.</summary>
    /// <param name="folder">The folder the game keeps its preferences in, from <c>Game/Game.json</c>.</param>
    /// <returns>The file's path.</returns>
    public static string PathIn(string folder) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), folder, FileName);

    /// <summary>Reads the preferences, or starts from the defaults when the file is missing or unreadable.</summary>
    /// <param name="path">The config file, such as from <see cref="PathIn"/>.</param>
    /// <param name="triangles">How many triangles the phase strip has.</param>
    /// <returns>The preferences, with exactly <paramref name="triangles"/> triangle settings.</returns>
    public static PlayerPreferences Load(string path, int triangles)
    {
        var preferences = new PlayerPreferences(path);
        Stored read = Read(path);
        bool[] stored = read.AutoAdvancePhase;
        preferences.MapEditorTutorialOffered = read.MapEditorTutorialOffered;
        preferences.DungeonStyle = read.DungeonStyle;
        preferences.AutoAdvancePhase = new bool[Math.Max(0, triangles)];
        Array.Copy(stored, preferences.AutoAdvancePhase, Math.Min(stored.Length, preferences.AutoAdvancePhase.Length));
        return preferences;
    }

    /// <summary>Reads the preferences with the phase strip's settings as they were stored, whatever their number.</summary>
    /// <param name="path">The config file, such as from <see cref="PathIn"/>.</param>
    /// <returns>The preferences.</returns>
    public static PlayerPreferences LoadAll(string path) => Load(path, Read(path).AutoAdvancePhase.Length);

    /// <summary>Reads the config file as it was stored.</summary>
    /// <param name="path">The config file.</param>
    /// <returns>What the file holds, or the defaults when it is missing or cannot be read.</returns>
    private static Stored Read(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                Stored? stored = JsonSerializer.Deserialize<Stored>(File.ReadAllText(path));
                return new Stored(stored?.AutoAdvancePhase ?? [], stored?.MapEditorTutorialOffered ?? false, stored?.DungeonStyle);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
        }

        return new Stored([], false);
    }

    /// <summary>Writes the preferences to the config file. A file that cannot be written is ignored, because losing a preference must never stop a game.</summary>
    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            File.WriteAllText(_path, JsonSerializer.Serialize(new Stored(AutoAdvancePhase, MapEditorTutorialOffered, DungeonStyle), Options));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
        }
    }

    /// <summary>The config file's contents, as they are written.</summary>
    /// <param name="AutoAdvancePhase">For each triangle in the phase strip, whether the game moves on by itself.</param>
    /// <param name="MapEditorTutorialOffered">Whether the map editor has already offered its tutorial.</param>
    /// <param name="DungeonStyle">The name of the dungeon graphics style the player chose, if any.</param>
    private sealed record Stored(bool[] AutoAdvancePhase, bool MapEditorTutorialOffered = false, string? DungeonStyle = null);
}
