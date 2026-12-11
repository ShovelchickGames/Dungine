// 261211_code
// 261211_documentation

using Microsoft.Xna.Framework;

namespace Dungine.Data;

/// <summary>AppData/Genre/DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json: the Dungeon Crawler Map Editor shown in Design Mode. Sizes are fractions of the window.</summary>
/// <param name="WindowWidth">The width the window takes while the editor is open, if the desktop has room.</param>
/// <param name="WindowHeight">The height the window takes while the editor is open, if the desktop has room.</param>
/// <param name="MobsFolder">The folder inside AppData with a folder for each mob, which a combat square picks from.</param>
/// <param name="Question">The question in Game/Messages.json that Esc and the window's Close button ask here.</param>
/// <param name="Font">The font settings file for the words.</param>
/// <param name="Text">The words on the screen.</param>
/// <param name="ButtonTextFraction">The size of the words on a question box's button as a part of its height.</param>
/// <param name="LabelTextFraction">The size of the message above the buttons as a part of the window's height.</param>
/// <param name="InfoTextFraction">The size of the tooltips' small text as a part of the window's height.</param>
/// <param name="FloorRowFraction">The height of the floor bar's controls, the Close button and one line of the floor list as a part of the window's height.</param>
/// <param name="ControlFont">The font settings file for the words on the floor bar, its list and the Close button.</param>
/// <param name="ControlTextFraction">The size of those words as a part of a control's height.</param>
/// <param name="StepSymbolFraction">The size of the bold "+" and "-" as a part of their buttons' height.</param>
/// <param name="ControlColor">The background of the floor bar's "+", "-" and box, and of the floor list.</param>
/// <param name="ControlHoverColor">One of those, or a line of the list, under the pointer.</param>
/// <param name="ControlSelectedColor">The box while its list is open, the list's chosen floor and its border.</param>
/// <param name="ControlTextColor">The words on the floor bar and its list.</param>
/// <param name="ControlScrollColor">The handle of the floor list's scroll bar.</param>
/// <param name="DisabledColor">The Save button while there is nothing to save.</param>
/// <param name="DisabledTextColor">Its words then.</param>
/// <param name="ReadyColor">The Save button while there is something to save, and the Close button.</param>
/// <param name="ReadyHoverColor">Either of them under the pointer.</param>
/// <param name="ReadyTextColor">Their words.</param>
/// <param name="MiniMapViewColor">The outline on the mini-map of the part the zoomed grid shows.</param>
/// <param name="MiniMapViewWidth">The width in pixels of that outline.</param>
/// <param name="ColumnLineColor">The lines that part the grid and its numbers from the columns either side.</param>
/// <param name="ColumnLineWidth">The width in pixels of those lines.</param>
/// <param name="PaintOptions">The options that, once picked, are painted by dragging over the grid.</param>
/// <param name="ComponentsTextFraction">The size of the right column's heading as a part of the window's height.</param>
/// <param name="VisibleDoorIconSide">The side in pixels of the visible two-way door's icon in the left column.</param>
/// <param name="DoorSideBoxSide">The side in pixels of the N, E, S and W buttons in the right column.</param>
/// <param name="DoorSideBoxGap">The space in pixels between those buttons.</param>
/// <param name="FloorScrollBarFraction">The width of the floor drop-down list's scroll bar as a part of the window's height.</param>
/// <param name="PromptWidthFraction">The width of a question box as a part of the window's width.</param>
/// <param name="PanelTextFraction">The size of the words in the options for a cell as a part of a line's height; the lines share the height left under the information.</param>
/// <param name="BackgroundColor">The screen behind the grid.</param>
/// <param name="GridColor">The graph-paper background of the grid.</param>
/// <param name="RightColumnColor">The background of the space right of the grid, where the cell information and options go (light yellow).</param>
/// <param name="GridLineColor">The lines between the grid's cells.</param>
/// <param name="Art">How cells and edges are drawn.</param>
/// <param name="HoverColor">A button or chooser line under the pointer.</param>
/// <param name="GlowColor">The light that circles options that are set.</param>
/// <param name="GlowWidth">The width in pixels of that light's core.</param>
/// <param name="GlowSeconds">How long the light takes to go once round.</param>
/// <param name="CheckColor">The fill of a ticked box.</param>
/// <param name="TextBoxColor">A text box.</param>
/// <param name="FocusColor">The text box being typed in.</param>
/// <param name="ButtonColor">A button's fill.</param>
/// <param name="ButtonBorderColor">A button's and a question box's outline.</param>
/// <param name="PanelColor">A question box's fill.</param>
/// <param name="TextColor">The words.</param>
/// <param name="DimTextColor">The floor's name and the cell information.</param>
/// <param name="LeftColumnColor">The background of the space left of the grid (off-white).</param>
/// <param name="LeftColumnTextColor">The words on the left column's background: the message and the floors not shown.</param>
/// <param name="IconOutlineColor">The border round each icon of the options.</param>
/// <param name="IconBorderWidth">The width in pixels of that border, drawn inside the icon, which is as big as a grid cell.</param>
/// <param name="CompassBoxSide">The side in pixels of a tick box of a compass block.</param>
/// <param name="CompassBoxGap">The distance in pixels from a compass block's icon to each of its tick boxes.</param>
/// <param name="CompassPerRow">How many compass blocks (an icon with its N, E, S and W tick boxes round it) stand side by side in the options; 1 or more.</param>
/// <param name="TooltipColor">The box of a tooltip.</param>
/// <param name="TooltipTextColor">The words of a tooltip.</param>
/// <param name="GridNumberMargin">The width in pixels of the strip on each side of the grid that holds the column and row numbers.</param>
/// <param name="GridNumberTextFraction">The numbers' text size as a part of the window's height.</param>
/// <param name="GridNumberColor">The numbers.</param>
/// <param name="ZoomMinCells">The cells across and down the grid shows when zoomed in as far as it goes.</param>
/// <param name="ZoomStepCells">The cells a notch of the mouse wheel takes from, or adds to, what the grid shows.</param>
internal sealed record MapEditorSettings(
    int WindowWidth, int WindowHeight, string MobsFolder, string Question, string Font, MapEditorText Text,
    float ButtonTextFraction, float LabelTextFraction,
    float InfoTextFraction, float FloorRowFraction, float FloorScrollBarFraction, float PromptWidthFraction, float PanelTextFraction,
    Color BackgroundColor, Color GridColor, Color GridLineColor, MapEditorArtSettings Art,
    Color HoverColor, Color GlowColor, int GlowWidth, float GlowSeconds, Color CheckColor, Color TextBoxColor, Color FocusColor, Color ButtonColor,
    Color ButtonBorderColor, Color PanelColor, Color TextColor, Color DimTextColor, Color LeftColumnColor, Color RightColumnColor, Color LeftColumnTextColor,
    Color TooltipColor, Color TooltipTextColor, Color IconOutlineColor, int IconBorderWidth, int CompassBoxSide, int CompassBoxGap, int CompassPerRow,
    int GridNumberMargin, float GridNumberTextFraction, Color GridNumberColor, int ZoomMinCells, int ZoomStepCells,
    string ControlFont, float ControlTextFraction, Color ControlColor, Color ControlHoverColor, Color ControlSelectedColor,
    Color ControlTextColor, Color ControlScrollColor, Color DisabledColor, Color DisabledTextColor, Color ReadyColor,
    Color ReadyHoverColor, Color ReadyTextColor, Color MiniMapViewColor, int MiniMapViewWidth,
    float StepSymbolFraction, Color ColumnLineColor, int ColumnLineWidth, string[] PaintOptions,
    float ComponentsTextFraction, int VisibleDoorIconSide, int DoorSideBoxSide, int DoorSideBoxGap,
    MapEditorPaletteSettings Palette, MapEditorInspectorText Inspector)
{
    /// <summary>Checks the numbers the screen cannot work without.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <returns>These settings.</returns>
    /// <exception cref="InvalidDataException">A count or fraction is out of range.</exception>
    public MapEditorSettings Validate(string file)
    {
        if (Text.Sides.Length != 4 || Text.EntranceOptions.Length != 4)
            throw new InvalidDataException($"{file}: \"sides\" and \"entranceOptions\" each need four entries.");
        if (GlowWidth is < 1 or > 8 || GlowSeconds <= 0 || ComponentsTextFraction is <= 0 or > 0.1f
            || VisibleDoorIconSide is < 16 or > 64 || DoorSideBoxSide is < 16 or > 64 || DoorSideBoxGap is < 0 or > 12)
            throw new InvalidDataException($"{file}: a glow, component or door box setting is out of range.");
        if (ColumnLineWidth is < 0 or > 20)
            throw new InvalidDataException($"{file}: \"columnLineWidth\" must be from 0 to 20.");
        if (ZoomMinCells < 1 || ZoomStepCells < 1)
            throw new InvalidDataException($"{file}: \"zoomMinCells\" and \"zoomStepCells\" must be at least 1.");
        if (CompassPerRow is < 1 or > 3)
            throw new InvalidDataException($"{file}: \"compassPerRow\" must be from 1 to 3.");
        if (IconBorderWidth is < 0 or > 6 || CompassBoxSide is < 6 or > 40 || CompassBoxGap is < 0 or > 12)
            throw new InvalidDataException($"{file}: \"iconBorderWidth\", \"compassBoxSide\" or \"compassBoxGap\" is out of range.");
        if (GridNumberMargin < 0 || GridNumberTextFraction is <= 0 or > 0.05f)
            throw new InvalidDataException($"{file}: \"gridNumberMargin\" or \"gridNumberTextFraction\" is out of range.");
        if (WindowWidth < 640 || WindowHeight < 480)
            throw new InvalidDataException($"{file}: \"windowWidth\" and \"windowHeight\" must be at least 640 and 480.");
        if (ControlTextFraction is <= 0 or > 1 || StepSymbolFraction is <= 0 or > 1.5f || MiniMapViewWidth is < 1 or > 6
            || ButtonTextFraction is <= 0 or > 1 || LabelTextFraction is <= 0 or > 0.2f || InfoTextFraction is <= 0 or > 0.2f
            || FloorRowFraction is <= 0 or > 0.2f || FloorScrollBarFraction is <= 0 or > 0.05f || PromptWidthFraction is <= 0 or > 1
            || PanelTextFraction is <= 0 or > 1)
            throw new InvalidDataException($"{file}: a size fraction is out of range.");
        if (Art.ReferenceHeight < 1 || Art.LineWidth < 1 || Art.DoorWhiteFraction is < 0 or > 0.5f
            || Art.ChipFraction is <= 0 or > 0.5f || Art.SymbolTextFraction is <= 0 or > 1)
            throw new InvalidDataException($"{file}: \"art\" has a size or fraction out of range.");
        if (string.IsNullOrWhiteSpace(MobsFolder))
            throw new InvalidDataException($"{file}: \"mobsFolder\" must name a folder.");
        Palette.Validate(file);
        if (Inspector.Sides.Length != 4)
            throw new InvalidDataException($"{file}: \"inspector.sides\" needs four entries.");
        return this;
    }
}

/// <summary>The words of the inspector, the right column's form for the selected cell.</summary>
/// <param name="Cell">The heading; <c>{0}</c> and <c>{1}</c> stand for the cell's column and row.</param>
/// <param name="Floor">The label of the cell's floor tile.</param>
/// <param name="Ceiling">The label of the cell's ceiling tile.</param>
/// <param name="Sides">The labels of the four sides, north first.</param>
/// <param name="Objects">The heading over the objects.</param>
/// <param name="NoObjects">What shows when the cell has none.</param>
/// <param name="Add">The button that opens the list of object types.</param>
/// <param name="WhichSide">The heading over the four sides to put an object on; <c>{0}</c> stands for the type.</param>
/// <param name="NotSet">What a cell or side property shows before it is picked.</param>
/// <param name="WarpFrom">The title of the far end of a warp; <c>{0}</c> and <c>{1}</c> stand for the near end's column and row.</param>
/// <param name="PickCell">Shown while a click on a cell is awaited.</param>
/// <param name="PickEdge">Shown while a click near a side is awaited.</param>
internal sealed record MapEditorInspectorText(
    string Cell, string Floor, string Ceiling, string[] Sides, string Objects, string NoObjects, string Add, string WhichSide,
    string NotSet, string WarpFrom, string PickCell, string PickEdge);

/// <summary>The palette of the Dungeon Crawler Map Editor: tabs for the tile layers and the tools that paint them.</summary>
/// <param name="Tabs">The words on the tab buttons, in the order floor, ceiling, walls, objects.</param>
/// <param name="Tools">The words on the tool buttons, in the order select, paint, erase, rectangle, fill, pick.</param>
/// <param name="Actions">The words on the undo and redo buttons.</param>
/// <param name="LayerNames">The layers' names in a message, in the order of the tabs.</param>
/// <param name="SwatchSide">The side of a tile's picture in pixels.</param>
/// <param name="SwatchGap">The space between tiles in pixels.</param>
/// <param name="HintTextFraction">The size of the line under the tools as a part of the line's height.</param>
/// <param name="Selecting">What the line says while the select tool is in use.</param>
/// <param name="PickTile">What it says while a tool that paints is in use and no tile is picked.</param>
/// <param name="Painting">What it says while a tile is being painted; <c>{0}</c> stands for the tile's name.</param>
/// <param name="Erasing">What it says while the erase tool is in use; <c>{0}</c> stands for the layer's name.</param>
/// <param name="Rectangling">What it says while the rectangle tool has a floor or ceiling tile; <c>{0}</c> stands for the tile's name.</param>
/// <param name="Rooming">What it says while the rectangle tool has a wall or door; <c>{0}</c> stands for the tile's name.</param>
/// <param name="Filling">What it says while the fill tool has a tile; <c>{0}</c> stands for the tile's name.</param>
/// <param name="FillNotForWalls">What it says while the fill tool is used on the walls tab, where it does nothing.</param>
/// <param name="Picking">What it says while the pick tool is in use.</param>
/// <param name="NothingToUndo">The message when undo or redo has no step to go to.</param>
internal sealed record MapEditorPaletteSettings(
    string[] Tabs, string[] Tools, string[] Actions, string[] LayerNames, int SwatchSide, int SwatchGap, float HintTextFraction,
    string Selecting, string PickTile, string Painting, string Erasing, string Rectangling, string Rooming, string Filling,
    string FillNotForWalls, string Picking, string NothingToUndo)
{
    /// <summary>Checks the counts and sizes the palette cannot work without.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <exception cref="InvalidDataException">A list has the wrong length or a size is out of range.</exception>
    public void Validate(string file)
    {
        if (Tabs.Length != 4 || Tools.Length != 6 || Actions.Length != 2 || LayerNames.Length != 4)
            throw new InvalidDataException($"{file}: \"palette\" needs four \"tabs\" and \"layerNames\", six \"tools\" and two \"actions\".");
        if (SwatchSide is < 16 or > 120 || SwatchGap is < 0 or > 20 || HintTextFraction is <= 0 or > 1)
            throw new InvalidDataException($"{file}: \"palette\" has a size out of range.");
    }
}

/// <summary>How the Dungeon Crawler Map Editor draws the cells and edges of a floor. Lengths are in pixels of a grid <paramref name="ReferenceHeight"/> high.</summary>
/// <param name="ReferenceHeight">The grid height the lengths are for; a taller grid draws them larger.</param>
/// <param name="LineWidth">The thickness of grid lines, walls and doors.</param>
/// <param name="WallColor">A wall.</param>
/// <param name="DoorWhiteFraction">The part of a door's line at each end that is wall coloured; the rest, in the middle, is the door's colour.</param>
/// <param name="DoorColor">A visible door.</param>
/// <param name="HiddenDoorColor">A hidden door.</param>
/// <param name="TwoWayLength">The length of the line across a two-way door.</param>
/// <param name="ArrowheadLength">The length of an arrowhead on a door.</param>
/// <param name="ArrowheadHalfWidth">Half the width of an arrowhead on a door.</param>
/// <param name="StairsColor">The tile of stairs.</param>
/// <param name="StairsArrowColor">The arrow on stairs.</param>
/// <param name="TorchFlameColor">The flame of a torch drawn on the wall side of a cell.</param>
/// <param name="TorchStickColor">The stick of that torch.</param>
/// <param name="PitColor">The tile of a pit or chute.</param>
/// <param name="PitSymbolColor">The spikes on a pit and the slide on a chute.</param>
/// <param name="InaccessibleColor">The tile of an inaccessible cell.</param>
/// <param name="DarknessColor">The tile of darkness.</param>
/// <param name="RotatorColor">The tile of a rotator.</param>
/// <param name="RotatorSymbolColor">The arrow on a rotator.</param>
/// <param name="NoteColor">The tile of a comment, and the chip of a message or comment.</param>
/// <param name="LetterColor">The letter on a comment.</param>
/// <param name="LinkWidth">The thickness of the line from a selected teleporter to the other end of its link.</param>
/// <param name="SignColor">The wood of a message's sign.</param>
/// <param name="SignBorderColor">The edge of the sign.</param>
/// <param name="SignBoltColor">The bolts of a sign on a wall.</param>
/// <param name="SignWritingColor">The writing on the sign.</param>
/// <param name="PostColor">The post of a signpost.</param>
/// <param name="CommentLetter">The letter drawn on a comment.</param>
/// <param name="KeyColor">The tile of a key.</param>
/// <param name="KeyIconColor">The key on it.</param>
/// <param name="CombatColor">The tile of a combat.</param>
/// <param name="SkullColor">The skull on it.</param>
/// <param name="TeleporterColor">The tile of a teleporter.</param>
/// <param name="TeleporterLineColor">The double arrow on it.</param>
/// <param name="SealColor">The tile of a magic seal.</param>
/// <param name="SealLineColor">The zig-zag line on it.</param>
/// <param name="ChestFloorColor">The tile of a chest.</param>
/// <param name="ChestIconColor">The wood of the chest on it.</param>
/// <param name="ChestTrimIconColor">The band and clasp of that chest.</param>
/// <param name="EventColor">The tile of a special event.</param>
/// <param name="EventSymbolColor">The mark on it.</param>
/// <param name="EventSymbol">The words drawn on a special event.</param>
/// <param name="GateColor">The tile of the entrance and of the exit.</param>
/// <param name="GateTextColor">The word on them.</param>
/// <param name="EntranceText">The word on the entrance.</param>
/// <param name="ExitText">The word on the exit.</param>
/// <param name="SymbolTextFraction">The size of drawn words as a part of the cell.</param>
/// <param name="ChipFraction">The size of the chips, which show what else is noted on a cell, as a part of the cell.</param>
internal sealed record MapEditorArtSettings(
    int ReferenceHeight, int LineWidth, Color WallColor, float DoorWhiteFraction, Color DoorColor, Color HiddenDoorColor,
    float TwoWayLength, float ArrowheadLength, float ArrowheadHalfWidth, Color StairsColor,
    Color StairsArrowColor, Color PitColor, Color PitSymbolColor,
    Color InaccessibleColor, Color DarknessColor, Color RotatorColor, Color RotatorSymbolColor,
    Color NoteColor, Color LetterColor, string CommentLetter, Color KeyColor, Color KeyIconColor,
    Color CombatColor, Color SkullColor, Color TeleporterColor, Color TeleporterLineColor, Color SealColor,
    Color SealLineColor, Color ChestFloorColor, Color ChestIconColor, Color ChestTrimIconColor, Color EventColor, Color EventSymbolColor, string EventSymbol, float SymbolTextFraction,
    float ChipFraction, float LinkWidth, Color SignColor, Color SignBorderColor, Color SignBoltColor,
    Color SignWritingColor, Color PostColor, Color TorchFlameColor, Color TorchStickColor,
    Color GateColor, Color GateTextColor, string EntranceText, string ExitText);

/// <summary>The words on the Dungeon Crawler Map Editor.</summary>
/// <param name="Save">The Save button.</param>
/// <param name="NoFloorFiles">What the floor drop-down's place says when the floors folder holds no files.</param>
/// <param name="Saved">Before the file's name once it is saved.</param>
/// <param name="ToSource">After the file's name when it was saved in the source tree.</param>
/// <param name="ToGameOnly">After the file's name when it was saved only in the running game's files.</param>
/// <param name="NoSource">Shown on opening when there is no source tree to save to.</param>
/// <param name="SaveFailed">Before the reason when saving fails.</param>
/// <param name="Refused">When an option cannot be set on the selected cell, such as a door beside solid rock.</param>
/// <param name="KeyPending">Shown after a key is placed, while the door it opens is awaited.</param>
/// <param name="NotADoor">When the square or side clicked while a key waits for its door is not a door.</param>
/// <param name="TeleporterPending">Shown while the first square of a teleporter is picked and the second is awaited.</param>
/// <param name="NoSide">When a square is clicked with a door or light source picked and no side ticked.</param>
/// <param name="Sides">The letters beside the side tick boxes: north, east, south and west.</param>
/// <param name="Floor">A floor in the box, the list and the questions; <c>{0}</c> stands for its number.</param>
/// <param name="FloorLimit">When "+" is clicked and no more floors are allowed; <c>{0}</c> stands for the highest number.</param>
/// <param name="Floors">The count of floors in the message after several are saved; <c>{0}</c> stands for the count.</param>
/// <param name="Close">The button that leaves the editor for the game.</param>
/// <param name="Insert">The button left of a floor's name, which inserts a blank floor below it.</param>
/// <param name="Remove">The button right of a floor's name, which removes it.</param>
/// <param name="Info">The words of the cell information.</param>
/// <param name="Panel">The words of the options for the selected cell.</param>
/// <param name="Prompt">The words of the questions asked before something is lost.</param>
/// <param name="Tooltips">The words that appear by the pointer over each icon of the options, by the icon's key (see <c>PanelIcon</c>).</param>
/// <param name="Components">The heading of the right column.</param>
/// <param name="EntranceOptions">The tick boxes of the entrance, in the order of <c>EntranceSetting</c>.</param>
internal sealed record MapEditorText(
    string Save, string Close, string NoFloorFiles, string Saved, string ToSource, string ToGameOnly, string NoSource,
    string SaveFailed, string Refused, string NoSide, string[] Sides, string KeyPending, string NotADoor, string TeleporterPending, string Floor, string FloorLimit, string Floors, string Insert, string Remove, MapEditorInfoText Info,
    MapEditorPanelText Panel, MapEditorPromptText Prompt, Dictionary<string, string> Tooltips, string Components, string[] EntranceOptions);

/// <summary>The words of the questions the editor asks. <c>{0}</c> stands for a floor's name, or the numbers of the changed floors.</summary>
/// <param name="Unsaved">Asked before something that would lose the changes to floors that are not saved.</param>
/// <param name="SaveAll">Asked when Save is clicked, before the changed floors are written.</param>
/// <param name="Save">The answer that saves them first.</param>
/// <param name="Discard">The answer that throws them away.</param>
/// <param name="Cancel">The answer that does nothing.</param>
/// <param name="Insert">The title of the box that inserts a blank floor.</param>
/// <param name="Above">The choice to insert above the shown floor; <c>{0}</c> stands for it.</param>
/// <param name="Below">The choice to insert below it; <c>{0}</c> stands for it.</param>
/// <param name="Size">The heading of the new floor's width and height.</param>
/// <param name="Times">Between the width and the height.</param>
/// <param name="AddFloor">The button that inserts the floor.</param>
/// <param name="Clear">Asked when Delete is pressed on a selected square; <c>{0}</c> and <c>{1}</c> stand for its column and row.</param>
/// <param name="Remove">Asked before a floor is removed.</param>
/// <param name="Yes">The answer that goes ahead.</param>
/// <param name="No">The answer that does nothing.</param>
/// <param name="Failed">Before the reason when a floor cannot be inserted or removed.</param>
internal sealed record MapEditorPromptText(
    string Unsaved, string SaveAll, string Save, string Discard, string Cancel, string Insert, string Remove, string Yes, string No,
    string Failed, string Above, string Below, string Size, string Times, string AddFloor, string Clear);

/// <summary>The words of the options for the selected cell.</summary>
/// <param name="MagicSeal">The magic seal.</param>
/// <param name="Message">The message.</param>
/// <param name="Comment">The comment.</param>
/// <param name="Combat">The combat.</param>
/// <param name="Random">The word for the choice of a random mob, the first in a combat's list.</param>
/// <param name="SpecialEvent">The special event.</param>
internal sealed record MapEditorPanelText(
    string MagicSeal, string Message, string Comment, string Combat, string Random, string SpecialEvent);

/// <summary>The words of the cell information shown while the pointer is over a grid cell.</summary>
/// <param name="Cell">Before the cell's place on the floor, counted from the floor's top left.</param>
/// <param name="Type">Before the kind of cell.</param>
/// <param name="North">Before the edge on the cell's north side.</param>
/// <param name="East">Before the edge on the cell's east side.</param>
/// <param name="South">Before the edge on the cell's south side.</param>
/// <param name="West">Before the edge on the cell's west side.</param>
/// <param name="Teleporter">Before a teleporter's part and number.</param>
/// <param name="Hidden">Before the kind of a door that is hidden.</param>
/// <param name="Notes">Before the list of things noted on the cell.</param>
/// <param name="None">When there is nothing to say, such as no teleporter.</param>
/// <param name="Start">Before the way the party faces, in the cell where it starts.</param>
/// <param name="Opens">Before the door a key opens: the door's cell and the side of it, or <c>None</c> if the key has no door yet.</param>
internal sealed record MapEditorInfoText(
    string Cell, string Type, string North, string East, string South, string West, string Teleporter,
    string Hidden, string Notes, string None, string Start, string Opens);
