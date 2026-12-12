// 261212_code
// 261212_documentation

using Dungine.Rules;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Dungine.Data;

/// <summary>
/// The game's own dungeon, in <c>Genre/DungeonCrawler/DungeonGame.json</c>, a file of the game's cart: where its floors are.
/// The engine's dungeon and map editor files hold only what every game of the genre shares.
/// </summary>
/// <param name="Floor">The first floor, a floor file in <see cref="FloorsFolder"/>: the one the dungeon opens on, and the one a blank 32 by 32 floor is made as if it is missing.</param>
/// <param name="FloorsFolder">The folder inside AppData whose floor files the dungeon plays, the floor drop-down lists, and Save, the + and - buttons write to.</param>
internal sealed record DungeonGameSettings(string Floor, string FloorsFolder)
{
    /// <summary>The file, inside AppData.</summary>
    public const string File = "Genre/DungeonCrawler/DungeonGame.json";

    /// <summary>Reads and checks the game's dungeon file.</summary>
    /// <param name="data">The game data.</param>
    /// <returns>The settings.</returns>
    /// <exception cref="InvalidDataException">A file is missing, or the floor is not in the floors folder.</exception>
    public static DungeonGameSettings Load(GameData data)
    {
        DungeonGameSettings game = data.Load<DungeonGameSettings>(File);
        return string.IsNullOrWhiteSpace(game.FloorsFolder) || !game.Floor.Replace('\\', '/').StartsWith(game.FloorsFolder.TrimEnd('/') + "/", StringComparison.Ordinal)
            ? throw new InvalidDataException($"{File}: \"floorsFolder\" must name a folder and \"floor\" a file in it.")
            : game;
    }
}

/// <summary>AppData/Genre/DungeonCrawler/UI/DungeonCrawlerUI.json: the dungeon crawler's screen. Positions and sizes are in design pixels.</summary>
/// <param name="BlankFloor">The floor made if floor 1's file is the one to start on and is not there.</param>
/// <param name="EntranceQuestion">The question in Game/Messages.json asked on walking back onto an entrance that allows leaving.</param>
/// <param name="Question">The question in Game/Messages.json that Esc and the window's Close button ask here.</param>
/// <param name="DesignWidth">The width of the area the positions are written for, which scales to the window.</param>
/// <param name="DesignHeight">The height of that area.</param>
/// <param name="Font">The font settings file for the words.</param>
/// <param name="BackgroundColor">The screen behind the panels.</param>
/// <param name="PanelColor">The fill of the panels.</param>
/// <param name="PanelBorderColor">The panels' outline.</param>
/// <param name="View">The first-person view.</param>
/// <param name="ShowMap">Whether the top-down map of the level is drawn; it is kept for later and is off for now.</param>
/// <param name="Map">The top-down map of the level.</param>
/// <param name="Overlays">The map and message overlays on the view and the buttons in the left column that toggle them.</param>
/// <param name="Keys">The keys and gamepad buttons that move the party.</param>
/// <param name="Combat">The fights of combat squares.</param>
/// <param name="Movement">How long the party's smooth steps and turns take (<c>movement</c>); left out, <see cref="DungeonMovementSettings.Default"/>.</param>
internal sealed record DungeonSettings(
    BlankFloorSettings BlankFloor, string Question, int DesignWidth, int DesignHeight, string Font, Color BackgroundColor,
    Color PanelColor, Color PanelBorderColor, DungeonViewSettings View,
    bool ShowMap, DungeonMapSettings Map, DungeonOverlaySettings Overlays, DungeonKeys Keys, string EntranceQuestion, DungeonCombatSettings Combat,
    DungeonMovementSettings? Movement = null)
{
    /// <summary>How the party's moves are shown: the file's <c>movement</c>, or instant steps where it has none.</summary>
    public DungeonMovementSettings MovementOrDefault => Movement ?? DungeonMovementSettings.Default;

    /// <summary>Checks the sizes and counts that the screen cannot work without.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">A size, depth, distance or count is out of range.</exception>
    public DungeonSettings Validate(string file)
    {
        if (DesignWidth <= 0 || DesignHeight <= 0)
            throw new InvalidDataException($"{file}: \"designWidth\" and \"designHeight\" must be above 0.");
        if (View.Width <= 0 || View.Height <= 0 || View.Depth is < 1 or > 8)
            throw new InvalidDataException($"{file}: the view needs a size above 0 and a \"depth\" from 1 to 8.");
        if (View.NearDistance is <= 0 or > 1 || View.SideShadeFraction is < 0 or > 1)
            throw new InvalidDataException($"{file}: \"nearDistance\" must be above 0 and at most 1, and \"sideShadeFraction\" from 0 to 1.");
        if (View.StoneVariants is { } variants && (variants.Length != FloorDocument.WallStyleCount - 1
            || variants.Any(string.IsNullOrWhiteSpace)))
            throw new InvalidDataException($"{file}: stoneVariants must name three wall images in B, C, D order.");
        if (View.DirtFloorTextures is { } dirt && (dirt.Length != FloorDocument.DirtStyleCount || dirt.Any(string.IsNullOrWhiteSpace)))
            throw new InvalidDataException($"{file}: dirtFloorTextures must name four floor images in A, B, C, D order.");
        if (string.IsNullOrWhiteSpace(View.StoneTexture))
            throw new InvalidDataException($"{file}: \"stoneTexture\" must name the wall image.");
        if (string.IsNullOrWhiteSpace(View.OakDoorTexture) || string.IsNullOrWhiteSpace(View.SteelDoorTexture))
            throw new InvalidDataException($"{file}: \"oakDoorTexture\" and \"steelDoorTexture\" must name the door images.");
        if (!float.IsFinite(View.DoorOpenSeconds) || View.DoorOpenSeconds < 0 || !float.IsFinite(View.DoorOpenDegrees) || View.DoorOpenDegrees is < 0 or > 89)
            throw new InvalidDataException($"{file}: \"doorOpenSeconds\" must be 0 or more and \"doorOpenDegrees\" from 0 to 89.");
        if (View.ExitSign is { } exitSign && (string.IsNullOrWhiteSpace(exitSign.Text)
            || !float.IsFinite(exitSign.LightRadius) || exitSign.LightRadius <= 0
            || !float.IsFinite(exitSign.SwingDegrees) || exitSign.SwingDegrees is < 0 or > 20
            || !float.IsFinite(exitSign.SwingSeconds) || exitSign.SwingSeconds <= 0
            || !float.IsFinite(exitSign.SpinSeconds) || exitSign.SpinSeconds < 0 || exitSign.UnlitBrightness is not (>= 0 and <= 1)
            || exitSign.SurfaceGlow is not (>= 0 and <= 1) || exitSign.HaloStrength is not (>= 0 and <= 1)))
            throw new InvalidDataException($"{file}: exitSign needs text, positive lightRadius and swingSeconds, and swingDegrees from 0 to 20, spinSeconds of 0 or more, and unlitBrightness, surfaceGlow and haloStrength from 0 to 1.");
        if (View.EditorCorner < 1)
            throw new InvalidDataException($"{file}: \"editorCorner\" must be above 0.");
        if (string.IsNullOrWhiteSpace(BlankFloor.Name) || BlankFloor.Width < 1 || BlankFloor.Height < 1)
            throw new InvalidDataException($"{file}: \"blankFloor\" needs a \"name\" and a \"width\" and \"height\" above 0.");
        if (Combat is null || string.IsNullOrWhiteSpace(Combat.MobsFolder) || string.IsNullOrWhiteSpace(Combat.LeaveButton))
            throw new InvalidDataException($"{file}: \"combat\" needs a \"mobsFolder\" and a \"leaveButton\".");
        MovementOrDefault.Validate(file);
        if (Overlays.Options is not { WindowFraction: > 0 and <= 1, DimOpacity: >= 0 and <= 1 } options
            || string.IsNullOrWhiteSpace(options.Button) || string.IsNullOrWhiteSpace(options.Close))
            throw new InvalidDataException($"{file}: \"options\" needs a \"button\" and \"close\", a \"windowFraction\" above 0 and at most 1, and a \"dimOpacity\" from 0 to 1.");
        if (options.Styles is not { Length: >= 2 } styles || styles.Any(style => string.IsNullOrWhiteSpace(style.Name) || style.FramesPerSecond is < 1 or > 240)
            || styles.Select(style => style.Name).Distinct().Count() != styles.Length || styles.All(style => style.Name != options.DefaultStyle))
            throw new InvalidDataException($"{file}: \"options\" needs two or more different \"styles\", each with a \"name\" and \"framesPerSecond\" from 1 to 240, and a \"defaultStyle\" that names one.");
        return this;
    }
}

/// <summary>How long a smooth step and a smooth turn take: "movement" in DungeonCrawlerUI.json. Whether moves are smooth is the graphics style's choice.</summary>
/// <param name="StepSeconds">How long a smooth step to the next square takes.</param>
/// <param name="TurnSeconds">How long a smooth quarter turn takes.</param>
internal sealed record DungeonMovementSettings(float StepSeconds, float TurnSeconds)
{
    /// <summary>What a file with no <c>movement</c> gets.</summary>
    public static DungeonMovementSettings Default { get; } = new(0.25f, 0.22f);

    /// <summary>Checks that the durations are sensible.</summary>
    /// <param name="file">The file named in the error.</param>
    /// <exception cref="InvalidDataException">A duration is not from 0.05 to 2 seconds.</exception>
    public void Validate(string file)
    {
        if (!float.IsFinite(StepSeconds) || StepSeconds is < 0.05f or > 2 || !float.IsFinite(TurnSeconds) || TurnSeconds is < 0.05f or > 2)
            throw new InvalidDataException($"{file}: \"movement\" needs \"stepSeconds\" and \"turnSeconds\" from 0.05 to 2.");
    }
}

/// <summary>One stop of the Options slider: how the dungeon is animated.</summary>
/// <param name="Name">The words under the stop.</param>
/// <param name="FramesPerSecond">How often everything animated in the view (torches, the exit sign, moves and doors) changes.</param>
/// <param name="Smooth">Whether steps, turns and door openings are animated; if not, they happen at once.</param>
/// <param name="SyncTorches">Whether every torch flickers and burns in step with the others.</param>
internal sealed record DungeonStyle(string Name, int FramesPerSecond, bool Smooth, bool SyncTorches);

/// <summary>The fights of combat squares: "combat" in DungeonCrawlerUI.json.</summary>
/// <param name="MobsFolder">The folder inside AppData that holds one folder for each mob.</param>
/// <param name="LeaveButton">The button that ends a finished fight and returns to the dungeon.</param>
internal sealed record DungeonCombatSettings(string MobsFolder, string LeaveButton);

/// <summary>AppData/Genre/DungeonCrawler/Dungeon.json: the limits of a dungeon, which the crawler and the map editor share.</summary>
/// <param name="MaxFloorSize">The most cells a floor can be across or down; the editor's square grid is this size.</param>
/// <param name="MaxFloorNumber">The highest floor number. Floors count from 1; floor 0 is kept for a possible special floor.</param>
internal sealed record DungeonLimits(int MaxFloorSize, int MaxFloorNumber)
{
    /// <summary>The file inside AppData.</summary>
    public const string File = "Genre/DungeonCrawler/Dungeon.json";

    /// <summary>Reads and checks the limits.</summary>
    /// <param name="data">The loader for the AppData files.</param>
    /// <returns>The limits.</returns>
    /// <exception cref="InvalidDataException">The file is wrong.</exception>
    public static DungeonLimits Load(GameData data)
    {
        DungeonLimits limits = data.Load<DungeonLimits>(File);
        return limits is { MaxFloorSize: >= 1, MaxFloorNumber: >= 1 and <= 99 }
            ? limits
            : throw new InvalidDataException($"{File}: \"maxFloorSize\" must be at least 1 and \"maxFloorNumber\" from 1 to 99.");
    }
}

/// <summary>The blank floor made when there is no floor 1.</summary>
/// <param name="Name">The floor's name.</param>
/// <param name="Width">The number of cells across.</param>
/// <param name="Height">The number of cells down.</param>
internal sealed record BlankFloorSettings(string Name, int Width, int Height);

/// <summary>The first-person view of the dungeon.</summary>
/// <param name="Width">The width of the view's shape; only its ratio to <paramref name="Height"/> matters, as the view fills the window's height and sits in the middle.</param>
/// <param name="Height">The height of the view's shape.</param>
/// <param name="Depth">How many cells ahead are drawn.</param>
/// <param name="NearDistance">How far from the party a cell fills the view's height, as a part of a cell: smaller shows more of the walls beside the party.</param>
/// <param name="CeilingColor">The ceiling, near the party.</param>
/// <param name="FloorColor">The floor, near the party.</param>
/// <param name="WallColor">The tint of wall faces that look at the party.</param>
/// <param name="DoorColor">The wood of the doors, of every kind.</param>
/// <param name="SignColor">The wood of a message's sign, on a wall or on a signpost.</param>
/// <param name="SignBorderColor">The edge of the sign.</param>
/// <param name="SignWritingColor">The writing on the sign.</param>
/// <param name="PostColor">The post of a signpost.</param>
/// <param name="KeyColor">The silver of a key lying on the floor.</param>
/// <param name="ChestColor">The wood of a chest standing on the floor.</param>
/// <param name="ChestTrimColor">The lid and clasp of a chest.</param>
/// <param name="SideShadeFraction">How bright the sides of walls are, as a part of <paramref name="WallColor"/>.</param>
/// <param name="FogColor">The colour everything fades to with distance.</param>
/// <param name="StoneTexture">The wall texture path inside AppData.</param>
/// <param name="EditorCorner">The side, in pixels of the view's design height, of the square in the view's upper-left corner that opens the map editor in Design Mode.</param>
/// <param name="OakDoorTexture">The rectangular oak door sprite path inside AppData.</param>
/// <param name="SteelDoorTexture">The steel plate door sprite path inside AppData.</param>
/// <param name="ExitSign">The appearance and animation of the illuminated exit marker.</param>
/// <param name="StoneVariants">Additional wall texture paths in B, C, D order.</param>
/// <param name="DirtFloorTextures">The dirt floor texture paths in A, B, C, D order; the floor is a flat colour where none is named.</param>
/// <param name="DoorOpenSeconds">How long a door takes to swing open before the party steps through; 0 opens it at once.</param>
/// <param name="DoorOpenDegrees">How far a door swings open, from 0 to 89.</param>
/// <param name="TorchParticles">The particle effect files (<see cref="ParticleEffect"/>) every torch gives off, inside AppData, drawn in this order; a torch gives off none where none are named.</param>
internal sealed record DungeonViewSettings(
    int Width, int Height, int Depth, float NearDistance, Color CeilingColor, Color FloorColor,
    Color WallColor, Color DoorColor, float SideShadeFraction, Color FogColor, string StoneTexture, Color SignColor,
    Color SignBorderColor, Color SignWritingColor, Color PostColor, Color KeyColor, Color ChestColor, Color ChestTrimColor, int EditorCorner,
    string OakDoorTexture = "Genre/DungeonCrawler/Asset/OakDoor_C.png", string SteelDoorTexture = "Genre/DungeonCrawler/Asset/SteelDoor_C.png",
    DungeonExitSignSettings? ExitSign = null, string[]? StoneVariants = null, string[]? DirtFloorTextures = null,
    float DoorOpenSeconds = 0.5f, float DoorOpenDegrees = 85, string[]? TorchParticles = null)
{
    /// <summary>The view's area in a window: as tall as the window and against its right edge, or as wide as the window if it is too narrow.</summary>
    /// <param name="window">The window's size in pixels.</param>
    /// <returns>The view's area, in window pixels.</returns>
    public Rectangle AreaIn(Point window) => Scenes.DungeonLayout.ViewArea(window, Width, Height);
}

/// <summary>The illuminated exit marker in the first-person view.</summary>
/// <param name="Text">The lettering repeated around the cylinder.</param>
/// <param name="BodyColor">The glowing cylinder's red.</param>
/// <param name="TextColor">The colour of the lettering.</param>
/// <param name="LightColor">The colour cast on nearby surfaces.</param>
/// <param name="LightRadius">How many cells the light travels before fading out.</param>
/// <param name="SwingDegrees">The pendulum's maximum tilt in degrees.</param>
/// <param name="SwingSeconds">The duration of one swing cycle in seconds.</param>
/// <param name="SpinSeconds">How long the lettering takes to go once round the light; 0 holds it still.</param>
/// <param name="UnlitBrightness">How bright a sign that is not lit is drawn, from 0 to 1.</param>
/// <param name="SurfaceGlow">How strongly the light reflects in small patches on the walls and ceiling of its square, from 0 to 1.</param>
/// <param name="HaloStrength">How strong the glow around a lit sign itself is, from 0 to 1.</param>
internal sealed record DungeonExitSignSettings(
    string Text, Color BodyColor, Color TextColor, Color LightColor, float LightRadius, float SwingDegrees, float SwingSeconds,
    float SpinSeconds = 6, float UnlitBrightness = 0.45f,
    float SurfaceGlow = 0.55f, float HaloStrength = 0.6f)
{
    /// <summary>The exit sign used when the view's settings have no <c>exitSign</c>.</summary>
    public static DungeonExitSignSettings Default { get; } =
        new("EXIT", new Color(228, 21, 32), Color.White, new Color(255, 30, 36), 2, 5, 3.4f);
}

/// <summary>
/// The top-down map of the current level, drawn when the settings turn it on. Each cell of the
/// map is a square, as large as will fit inside the area, and the map sits in the middle of it.
/// </summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="Height">The height.</param>
/// <param name="Padding">The space between the area's edge and the map.</param>
/// <param name="FloorColor">An open cell.</param>
/// <param name="WallColor">A wall cell, and the walls between cells.</param>
/// <param name="DoorColor">A door between cells.</param>
/// <param name="OneWayColor">A one-way door between cells.</param>
/// <param name="PartyColor">The cell the party stands in.</param>
/// <param name="FacingColor">The mark on the side of the party's cell that it faces.</param>
/// <param name="Opacity">How solid the map is over the view, from 0 (invisible) to 1.</param>
internal sealed record DungeonMapSettings(
    int X, int Y, int Width, int Height, int Padding, Color FloorColor, Color WallColor, Color DoorColor, Color OneWayColor,
    Color PartyColor, Color FacingColor, float Opacity = 1)
{
    /// <summary>The area's bounds.</summary>
    public Rectangle Bounds => new(X, Y, Width, Height);
}

/// <summary>The keys and gamepad buttons for each move in the dungeon.</summary>
/// <param name="Forward">Step forward.</param>
/// <param name="Back">Step back.</param>
/// <param name="StrafeLeft">Step left.</param>
/// <param name="StrafeRight">Step right.</param>
/// <param name="TurnLeft">Turn left.</param>
/// <param name="TurnRight">Turn right.</param>
internal sealed record DungeonKeys(
    InputBinding Forward, InputBinding Back, InputBinding StrafeLeft, InputBinding StrafeRight, InputBinding TurnLeft,
    InputBinding TurnRight)
{
    /// <summary>Each move with its binding.</summary>
    public (DungeonMove Move, InputBinding Binding)[] All =>
    [
        (DungeonMove.Forward, Forward), (DungeonMove.Back, Back), (DungeonMove.StrafeLeft, StrafeLeft),
        (DungeonMove.StrafeRight, StrafeRight), (DungeonMove.TurnLeft, TurnLeft), (DungeonMove.TurnRight, TurnRight),
    ];
}

/// <summary>The overlays the left column's buttons switch on and off over the first-person view.</summary>
/// <param name="ShowMessages">Whether the messages show when the screen opens; the map's is <c>showMap</c>.</param>
/// <param name="Buttons">The buttons in the left column.</param>
/// <param name="Messages">The messages in the view's upper-left corner.</param>
/// <param name="Text">The words the messages are made of.</param>
/// <param name="Options">The Options button at the bottom of the left column and the window it opens.</param>
internal sealed record DungeonOverlaySettings(bool ShowMessages, DungeonOverlayButtons Buttons, DungeonMessageSettings Messages, DungeonText Text, DungeonOptionsSettings Options);

/// <summary>The Options button and window of the dungeon: "options" in "overlays" in DungeonCrawlerUI.json.</summary>
/// <param name="Button">The words on the button at the bottom of the left column.</param>
/// <param name="Title">The heading of the window.</param>
/// <param name="StyleLabel">The words beside the style slider.</param>
/// <param name="Close">The words on the window's close button.</param>
/// <param name="WindowFraction">How much of the game window's width and height the window takes, above 0 and at most 1.</param>
/// <param name="DimOpacity">How strongly the screen behind the window is darkened, 0 to 1.</param>
/// <param name="Styles">The graphics styles, the slider's stops from left to right.</param>
/// <param name="DefaultStyle">The name of the style used until the player picks one.</param>
internal sealed record DungeonOptionsSettings(string Button, string Title, string StyleLabel, string Close, float WindowFraction, float DimOpacity,
    DungeonStyle[] Styles, string DefaultStyle)
{
    /// <summary>The style with a name, or the default one when no stop has it.</summary>
    /// <param name="name">The name, such as a player's saved choice; may be <see langword="null"/>.</param>
    /// <returns>The style.</returns>
    public DungeonStyle StyleNamed(string? name) =>
        Styles.FirstOrDefault(style => style.Name == name) ?? Styles.First(style => style.Name == DefaultStyle);
}

/// <summary>The square buttons that stack down the left column: the map, then the messages.</summary>
/// <param name="X">The left edge of the buttons, in design pixels.</param>
/// <param name="Y">The top edge of the first button.</param>
/// <param name="Size">The width and height of a button.</param>
/// <param name="Gap">The space between buttons.</param>
/// <param name="Color">The fill of a button that is off.</param>
/// <param name="ActiveColor">The fill of a button that is on.</param>
/// <param name="IconColor">The picture on a button.</param>
/// <param name="HoverColor">The outline of the button under the pointer.</param>
internal sealed record DungeonOverlayButtons(int X, int Y, int Size, int Gap, Color Color, Color ActiveColor, Color IconColor, Color HoverColor)
{
    /// <summary>The area of a button, counting from the top.</summary>
    /// <param name="index">The button's place, 0 for the first.</param>
    /// <returns>The area, in design pixels.</returns>
    public Rectangle AreaOf(int index) => new(X, Y + index * (Size + Gap), Size, Size);

    /// <summary>The area of the Options button, which stands at the bottom of the column.</summary>
    /// <param name="designHeight">The height of the design area.</param>
    /// <returns>The area, in design pixels.</returns>
    public Rectangle BottomArea(int designHeight) => new(X, designHeight - Y - Size, Size, Size);
}

/// <summary>The floor's name and the latest messages in the view's upper-left corner.</summary>
/// <param name="X">The left edge, in design pixels.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width.</param>
/// <param name="TextSize">The size of the words.</param>
/// <param name="Lines">How many messages show, the newest at the bottom.</param>
/// <param name="Opacity">How solid the panel and words are over the view, from 0 to 1.</param>
/// <param name="TextColor">The newest message.</param>
/// <param name="DimTextColor">The floor's name and the older messages.</param>
internal sealed record DungeonMessageSettings(int X, int Y, int Width, int TextSize, int Lines, float Opacity, Color TextColor, Color DimTextColor);

/// <summary>The words the dungeon says as the party moves.</summary>
/// <param name="Bump">A wall is in the way.</param>
/// <param name="Locked">A locked door is in the way.</param>
/// <param name="KeyTaken">The party picks up a key.</param>
/// <param name="Ascend">The party climbs to a floor; {floor} is its name.</param>
/// <param name="SealedDown">A stair down that goes nowhere.</param>
/// <param name="Won">A fight is won; {mob} is the opponent.</param>
/// <param name="Lost">A fight is lost; {mob} is the opponent.</param>
/// <param name="MapButton">The name of the map button.</param>
/// <param name="MessagesButton">The name of the messages button.</param>
internal sealed record DungeonText(
    string Bump, string Locked, string KeyTaken, string Ascend, string SealedDown, string Won, string Lost, string MapButton, string MessagesButton);
