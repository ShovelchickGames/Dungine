// 261211_code
// 261211_documentation

using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Dungine.Data;

/// <summary>AppData/Game/Game.json</summary>
/// <param name="WindowTitle">The window's title.</param>
/// <param name="TitleText">The title shown on the title screen.</param>
/// <param name="StartWindowWidth">The fixed window's width in pixels, for the intros and the title screen.</param>
/// <param name="StartWindowHeight">The fixed window's height in pixels.</param>
/// <param name="WindowWidth">The width in pixels the window takes when play begins.</param>
/// <param name="WindowHeight">The height in pixels the window takes when play begins.</param>
/// <param name="MinWindowWidth">The least width the window can be resized to.</param>
/// <param name="MinWindowHeight">The least height the window can be resized to.</param>
/// <param name="PreferencesFolder">The name of the folder, in the player's application-data folder, that holds their saved preferences.</param>
internal sealed record GameSettings(
    string WindowTitle, string TitleText, int StartWindowWidth, int StartWindowHeight,
    int WindowWidth, int WindowHeight, int MinWindowWidth, int MinWindowHeight, string PreferencesFolder)
{
    /// <summary>The file, inside AppData.</summary>
    public const string File = "Game/Game.json";

    /// <summary>Checks that every window size is above zero, since the window's shape is worked out from them.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">A size is zero or less.</exception>
    public GameSettings Validate(string file) =>
        StartWindowWidth > 0 && StartWindowHeight > 0 && WindowWidth > 0 && WindowHeight > 0
        && MinWindowWidth > 0 && MinWindowHeight > 0
            ? this
            : throw new InvalidDataException($"{file}: every window width and height must be above 0.");
}

/// <summary>AppData/Game/Input.json</summary>
/// <param name="Skip">The keys and buttons that skip the intro, which a click also does.</param>
/// <param name="Quit">What closes the game.</param>
/// <param name="FullScreen">What switches between the window and full screen, once play has begun.</param>
/// <param name="Confirm">What answers yes to a question the game asks.</param>
/// <param name="Cancel">What answers no to a question the game asks.</param>
internal sealed record InputSettings(
    InputBinding Skip, InputBinding Quit, InputBinding FullScreen, InputBinding Confirm, InputBinding Cancel)
{
    /// <summary>The file's path inside AppData.</summary>
    public const string File = "Game/Input.json";
}

/// <summary>The keys and gamepad buttons for one action.</summary>
/// <param name="Keys">The keyboard keys.</param>
/// <param name="Buttons">The gamepad buttons.</param>
/// <param name="Chords">Optional groups of keys that act together: the action is held when every key of a group is down, such as Control, Command and F.</param>
internal sealed record InputBinding(Keys[] Keys, Buttons[] Buttons, Keys[][]? Chords = null)
{
    /// <summary>Checks whether the action is held.</summary>
    /// <param name="keyboard">The keyboard state.</param>
    /// <param name="gamePad">The gamepad state.</param>
    /// <returns><see langword="true"/> if any of its keys or buttons is down, or all the keys of one of its chords.</returns>
    public bool IsDown(KeyboardState keyboard, GamePadState gamePad) =>
        Array.Exists(Keys, keyboard.IsKeyDown) || Array.Exists(Buttons, gamePad.IsButtonDown)
        || (Chords?.Any(chord => chord.Length > 0 && Array.TrueForAll(chord, keyboard.IsKeyDown)) ?? false);
}

/// <summary>A font settings file in AppData/Game/Fonts, such as <c>UiFont.json</c>: which font to draw text with.</summary>
/// <param name="File">The TrueType font file, with its path inside AppData. Its licence sits beside it.</param>
/// <param name="BaselineFraction">How far down a line the letters' baseline is, as a part of the text size; the font's own if left out.</param>
/// <param name="LineHeightFraction">The height of a line as a part of the text size; the font's own if left out.</param>
internal sealed record FontFile(string File, float? BaselineFraction = null, float? LineHeightFraction = null);

/// <summary>The area of a button.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
internal sealed record ButtonBox(int X, int Y, int Width, int Height)
{
    /// <summary>The area as a rectangle.</summary>
    public Rectangle Bounds => new(X, Y, Width, Height);
}

/// <summary>The screens of the game.</summary>
internal enum SceneId
{
    /// <summary>The studio logo, a still image held for a few seconds with no sound.</summary>
    StudioLogo,
    /// <summary>The animated studio intro.</summary>
    StudioIntro,
    /// <summary>The title screen.</summary>
    Title,
    /// <summary>The card battles.</summary>
    Board,
    /// <summary>The starting town.</summary>
    Town,
    /// <summary>The game's intro, a placeholder for now.</summary>
    Intro,
    /// <summary>The dungeon's intro, a placeholder for now. The town's well leads to it; it is not in the flow.</summary>
    DungeonIntro
}

/// <summary>The order of the screens: the engine's <c>Game/Intro/Flow.json</c> followed by the cart's <c>Game/Flow.json</c>.</summary>
/// <param name="Scenes">The screens in the order they show.</param>
/// <param name="Questions">
/// For a screen, the question in Game/Messages.json that Esc asks there (or the window's Close button, if answering yes
/// ends the game); a screen with none ends the game at once. Optional.
/// </param>
internal sealed record FlowSettings(SceneId[] Scenes, Dictionary<SceneId, string>? Questions = null)
{
    /// <summary>The intros every game shows, which the engine holds: the studio logo and "Powered by Dungine".</summary>
    public const string EngineFile = "Game/Intro/Flow.json";

    /// <summary>The rest of the flow, which the game's cart holds: the screens after the intros.</summary>
    public const string GameFile = "Game/Flow.json";

    /// <summary>Reads the engine's intros and the game's own flow, joins them in that order and checks the whole.</summary>
    /// <param name="data">The game data.</param>
    /// <returns>The joined flow.</returns>
    /// <exception cref="InvalidDataException">A file is missing or the flow is wrong.</exception>
    public static FlowSettings Load(GameData data)
    {
        FlowSettings intros = data.Load<FlowSettings>(EngineFile);
        FlowSettings game = data.Load<FlowSettings>(GameFile);
        Dictionary<SceneId, string> questions = new(intros.Questions ?? []);
        foreach ((SceneId scene, string question) in game.Questions ?? [])
            questions[scene] = question;
        return (new FlowSettings([.. intros.Scenes, .. game.Scenes], questions.Count == 0 ? null : questions)).Validate($"{EngineFile} and {GameFile}");
    }

    /// <summary>Checks that the flow ends at a screen that does not advance.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">A Town or Board screen appears before the end, the flow lacks a final screen, or a question names an unlisted screen.</exception>
    public FlowSettings Validate(string file)
    {
        if (Scenes.Length == 0 || Scenes[^1] is not (SceneId.Town or SceneId.Board)
            || Array.FindIndex(Scenes, scene => scene is SceneId.Town or SceneId.Board) != Scenes.Length - 1)
            throw new InvalidDataException($"{file}: Town or Board must appear as the final screen only.");

        foreach (SceneId scene in (IEnumerable<SceneId>?)Questions?.Keys ?? [])
        {
            if (!Scenes.Contains(scene))
                throw new InvalidDataException($"{file}: \"questions\" names {scene}, which is not in \"scenes\".");
        }

        return this;
    }
}
