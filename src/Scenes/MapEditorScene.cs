// 261211_code
// 261211_documentation

using Dungine.Data;
using Dungine.Rules;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Dungine.Scenes;

/// <summary>
/// The Dungeon Crawler Map Editor, shown in Design Mode where the town's well would start the dungeon crawler: a square grid as
/// tall as the window and centred across it. To its left, from the top: a mini-map of the whole floor; a bar with "+",
/// which inserts a blank floor below the chosen one, a box naming the chosen floor, which opens the list of every floor,
/// "-", which removes the chosen floor ("+" and "-" ask first), and Save, which asks, then writes every changed floor back
/// to the file it came from; the options (doors on a square's sides, stairs, pit, teleporter and so on), each a swatch of
/// its icon followed by its tick boxes and text boxes; and Close. An option changes the selected square, or, with none
/// selected, is picked and put on each square clicked next. The visible door's options also show right of the grid. A floor
/// keeps its unsaved changes (marked "*") while another is shown. The mouse wheel over the grid zooms in and out, and a
/// tooltip describes the cell under the pointer. Everything it shows is set in
/// Genre/DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json.
/// </summary>
internal sealed partial class MapEditorScene : IScene
{
    /// <summary>The map editor's settings path inside AppData.</summary>
    internal const string SettingsFile = "Genre/DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json";
    private const string TutorialFile = "Genre/DungeonCrawler/MapEditor/Tutorial.json";

    // A held Backspace deletes once, waits this long, then deletes this often.
    private const double BackspaceDelay = 0.4;
    private const double BackspaceRepeat = 0.04;
    private const int MaxTextLength = 120;
    private const int SelectionGlowWidth = 3;
    private const int DungeonBorderWidth = 5;

    private readonly GraphicsDevice _device;
    private readonly GameData _data;
    private readonly MapEditorSettings _settings;
    // The grid is as many cells across and down as the largest floor can be.
    private readonly DungeonLimits _limits;
    private readonly int _gridCells;
    private readonly SpriteBatch _sprites;
    private readonly RoundedShapes _rounded;
    private readonly UiFont _font;
    private readonly UiFont _controlFont;
    private readonly MapEditorArt _art;
    private readonly MapEditorPalette _palette;
    private readonly MapEditorTutorial _tutorial;
    private readonly PaletteLook _paletteLook;
    private readonly string _floorsFolder;
    private PaletteTab _tab = PaletteTab.Floor;
    private PaintTool _tool = PaintTool.Select;
    private FloorTile? _floorBrush;
    private FloorTile? _ceilingBrush;
    private FloorTile? _wallBrush;
    private readonly Dictionary<string, FloorHistory> _histories = [];
    // The corners of a rectangle being dragged out, and the side last painted.
    private (int X, int Y)? _rectFrom;
    private (int X, int Y)? _rectTo;
    private (int X, int Y, Facing Side)? _lastEdge;
    private bool _drawEdgeTextures;
    // The inspector: how far adding an object has got, and a cell or side an object is waiting to be told.
    private InspectorAddState _adding = InspectorAddState.Closed;
    private string? _addType;
    private PendingTarget? _pending;
    // Whether a drag that paints is under way, and the square it last painted.
    private bool _painting;
    private (int X, int Y)? _lastPainted;
    private List<FloorEntry> _floors = [];
    private Prompt? _prompt;
    private InsertQuestion? _insert;
    private double _spinHeld;
    private double _nextSpin;
    private PanelWidget? _component;
    private (Point From, MapEditorView View)? _panning;
    private Facing? _doorSide;
    private const string InspectorField = "obj:";
    private const string DoorWritingField = "door-writing";
    private const string DoorInkField = "door-ink";
    private bool _replaceDoorInk;
    private readonly Texture2D _oakDoor;
    private readonly Texture2D _steelDoor;
    private readonly FloorEdits _edits = new();
    private MapEditorView _view;
    private int _zoomTurned;
    private readonly RasterizerState _clipped = new() { ScissorTestEnable = true };
    private string? _loadedFile;
    private FloorEditor? _editor;
    private (int X, int Y)? _selected;
    // The first square of a teleporter, picked and waiting for the second.
    private (int X, int Y)? _pairFrom;
    private (int X, int Y)? _keyFrom;
    private string? _focus;
    private readonly List<MobChoice> _mobs;
    private bool _dropdownOpen;
    private bool _floorsOpen;
    private bool _canSave;
    private string _buffer = "";
    private KeyboardState _keyboardBefore = Keyboard.GetState();
    private double _backHeld;
    private double _nextBackspace;
    private string _label;
    private Point _pointer;
    private double _time;
    private int _floorScrollLine;
    private int _wheelTurned;
    private bool _draggingFloorScroll;
    private readonly Func<IScene> _close;
    private bool _closing;

    /// <summary>Loads the editor's settings.</summary>
    /// <param name="device">The graphics device to draw with.</param>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="close">Makes the screen the Close button leads to, the game.</param>
    /// <exception cref="InvalidDataException">The settings are not valid.</exception>
    public MapEditorScene(GraphicsDevice device, GameData data, Func<IScene> close)
    {
        _close = close;
        _device = device;
        _data = data;
        _settings = data.Load<MapEditorSettings>(SettingsFile).Validate(SettingsFile);
        DungeonViewSettings view = data.Load<DungeonSettings>(DungeonScene.SettingsFile).Validate(DungeonScene.SettingsFile).View;
        _oakDoor = DoorArt.FitToWall(device, data.LoadTexture(device, view.OakDoorTexture));
        _steelDoor = DoorArt.FitToWall(device, data.LoadTexture(device, view.SteelDoorTexture));
        _limits = DungeonLimits.Load(data);
        _gridCells = _limits.MaxFloorSize;
        _view = MapEditorView.Whole(_gridCells);
        _label = "";
        _sprites = new SpriteBatch(device);
        _rounded = new RoundedShapes(device);
        _font = new UiFont(device, data, _settings.Font);
        _controlFont = new UiFont(device, data, _settings.ControlFont);
        _art = new MapEditorArt(device, _font, _settings.Art);
        _palette = new MapEditorPalette(device, data, data.FloorRegistry, _settings.Palette);
        _paletteLook = new PaletteLook(_art, _rounded, _font, _controlFont, _settings.Palette.HintTextFraction, _settings.ControlTextFraction,
            _settings.LeftColumnTextColor, _settings.ControlColor, _settings.ControlHoverColor, _settings.ControlSelectedColor,
            _settings.ControlTextColor, _settings.GlowColor, _settings.HoverColor, _settings.IconOutlineColor, _settings.IconBorderWidth,
            _settings.GridColor, _settings.GridLineColor);
        _floorsFolder = DungeonGameSettings.Load(data).FloorsFolder;
        data.KeepInSource(_floorsFolder);
        _floors = FloorLibrary.List(data, _floorsFolder);
        _mobs = MobChoices.List(data, _settings.MobsFolder);
        if (_floors.FirstOrDefault(floor => floor.Number > 0) is { } first)
            LoadFile(first.File);
        // Without a source tree, as in a copy of the published game, say at once that saves go no further than this game.
        if (_label.Length == 0 && !data.IsKeptInSource(_floorsFolder))
            _label = _settings.Text.NoSource;
        _tutorial = new MapEditorTutorial(data.Load<TutorialSettings>(TutorialFile).Validate(TutorialFile));
        OfferTutorialOnce(data);
    }

    /// <summary>
    /// Asks whether the player wants the tutorial, the first time the editor opens on this computer. That it was asked is kept in
    /// the player's preferences, not in AppData, which a published game only reads.
    /// </summary>
    /// <param name="data">The loader for the AppData files, which names the preferences folder.</param>
    private void OfferTutorialOnce(GameData data)
    {
        PlayerPreferences preferences = PlayerPreferences.LoadAll(
            PlayerPreferences.PathIn(data.Load<GameSettings>(GameSettings.File).PreferencesFolder));
        if (preferences.MapEditorTutorialOffered)
            return;

        _tutorial.Offer();
        preferences.MapEditorTutorialOffered = true;
        preferences.Save();
    }

    /// <summary>The question Esc and the window's Close button ask here, a name in Game/Messages.json.</summary>
    public string Question => _settings.Question;

    /// <inheritdoc/>
    public bool ResizableWindow => true;

    /// <inheritdoc/>
    public Point? OwnWindowSize => new Point(_settings.WindowWidth, _settings.WindowHeight);

    /// <inheritdoc/>
    public bool ClosesOnQuit => _tutorial.IsActive || Asking || _component is not null || _dropdownOpen || _floorsOpen || _focus is not null || _pairFrom is not null || _keyFrom is not null || _selected is not null || Brushing || _pending is not null || _adding != InspectorAddState.Closed || _edits.Changed().Count > 0;

    /// <summary>Whether a question is on screen, which takes every click until it is answered.</summary>
    private bool Asking => _prompt is not null || _insert is not null;

    /// <summary>Where the parts of the box that inserts a floor are.</summary>
    private InsertPopupLayout InsertLayout => MapEditorLayout.InsertPopup(WindowWidth, WindowHeight);

    /// <summary>The right column's heading, the line under it and the space for what is below.</summary>
    private (Rectangle Title, Rectangle Rule, Rectangle Body) RightColumn => MapEditorLayout.RightColumn(
        WindowWidth, WindowHeight, GridArea.Right + _settings.GridNumberMargin + _settings.ColumnLineWidth, _settings.ComponentsTextFraction);

    /// <summary>Where the door options beside the grid are.</summary>
    private DoorOptionsLayout DoorOptions => MapEditorLayout.DoorOptions(RightColumn.Body,
        MapEditorLayout.Cell(GridArea, _gridCells, 0, 0).Width, _settings.DoorSideBoxSide, _settings.DoorSideBoxGap);

    /// <summary>The entrance's tick boxes in the right column.</summary>
    private Rectangle[] EntranceBoxes
    {
        get
        {
            Rectangle body = RightColumn.Body;
            body.Y += ComponentRowHeight + 12;
            return MapEditorLayout.EntranceBoxes(body, _settings.CompassBoxSide);
        }
    }

    private DungeonEdgeMark? DoorFace => _selected is { } cell && _doorSide is { } side
        && _editor?.IsDoor(cell.X, cell.Y, side) == true ? new DungeonEdgeMark(cell.X, cell.Y, side) : null;

    private bool ShowsDoorOptions => _selected is not null && _component?.Compass == FloorOptions.VisibleDoor;

    /// <summary>The entrance controls belong to the selected entrance square.</summary>
    private bool ShowsEntranceOptions => _component?.Option == FloorOptions.Entrance && _editor is { } editor
        && _selected == (editor.Start.X, editor.Start.Y);

    /// <summary>The window's width, in pixels.</summary>
    private int WindowWidth => _device.Viewport.Width;

    /// <summary>The window's height, in pixels.</summary>
    private int WindowHeight => _device.Viewport.Height;

    /// <summary>The grid's area.</summary>
    private Rectangle GridArea => MapEditorLayout.Grid(WindowWidth, WindowHeight, _settings.GridNumberMargin);

    /// <summary>The Close button, at the bottom of the left column.</summary>
    private Rectangle CloseButton => MapEditorLayout.CloseButton(WindowWidth, WindowHeight, _settings.FloorRowFraction);

    /// <summary>The Help button, at the bottom of the left column beside Close, which opens the tutorial.</summary>
    private Rectangle HelpButton
    {
        get
        {
            Rectangle close = CloseButton;
            return new Rectangle(MapEditorLayout.LeftColumn(WindowWidth, WindowHeight).X, close.Y, close.Width, close.Height);
        }
    }

    /// <summary>Finds a part of the editor by the name a tutorial page points at it with.</summary>
    /// <param name="name">One of <see cref="TutorialSettings.Spotlights"/>.</param>
    /// <returns>The part's area, or <see langword="null"/> when it is not on screen.</returns>
    private Rectangle? TutorialRegion(string name)
    {
        static Rectangle? Around(IEnumerable<Rectangle> areas) => areas.Any() ? areas.Aggregate(Rectangle.Union) : null;
        PaletteLayout palette = PaletteNow;
        return name switch
        {
            "leftColumn" => MapEditorLayout.LeftColumn(WindowWidth, WindowHeight),
            "miniMap" => MapEditorLayout.MiniMap(WindowWidth, WindowHeight, _settings.FloorRowFraction),
            "floorBar" => Around([FloorBar.Plus, FloorBar.Box, FloorBar.Minus, FloorBar.Save]),
            "floorTabs" => Around(FloorTabs.Tabs),
            "tabs" => Around(palette.Tabs),
            "tools" => Around(palette.Tools),
            "undoRedo" => Around(palette.Actions),
            "tiles" => Around(palette.Swatches),
            "grid" => GridArea,
            "rightColumn" => RightColumn.Body,
            "helpButton" => HelpButton,
            "closeButton" => CloseButton,
            "saveButton" => FloorBar.Save,
            _ => null,
        };
    }

    /// <summary>The "+" button, the box that opens the list of floors, the "-" button and the Save button, under the mini-map.</summary>
    private (Rectangle Plus, Rectangle Box, Rectangle Minus, Rectangle Save) FloorBar =>
        MapEditorLayout.FloorBar(WindowWidth, WindowHeight, _settings.FloorRowFraction);

    /// <summary>Where a click counts as on "+". The "+" and "-" are small, so a click a few pixels off still counts: their hit areas reach into the gaps beside them.</summary>
    private Rectangle PlusHit => new Rectangle(FloorBar.Plus.X - 2, FloorBar.Plus.Y - 3, FloorBar.Plus.Width + 4, FloorBar.Plus.Height + 6);

    /// <summary>Where a click counts as on "-", reaching into the gaps beside it as for <see cref="PlusHit"/>.</summary>
    private Rectangle MinusHit => new Rectangle(FloorBar.Minus.X - 2, FloorBar.Minus.Y - 3, FloorBar.Minus.Width + 4, FloorBar.Minus.Height + 6);

    /// <summary>The strip of floor tabs under the floor bar.</summary>
    private FloorTabsLayout FloorTabs => MapEditorLayout.FloorTabs(WindowWidth, WindowHeight, _settings.FloorRowFraction, _floors.Count,
        Math.Max(0, LoadedFloorIndex));

    /// <summary>The floor on the grid, which the "+" and "-" buttons work on, if it is one of the numbered floors.</summary>
    private FloorEntry? ChosenFloor => _floors.FirstOrDefault(floor => floor.File == _loadedFile && floor.Number > 0);

    /// <summary>Whether the chosen floor may be removed: only while there is another floor.</summary>
    private bool CanRemoveFloor => ChosenFloor is not null && _floors.Count > 1;

    /// <summary>The open list of floors as it is scrolled: a place for each floor in view, and the scroll bar if they do not all fit.</summary>
    private FloorListLayout FloorList => MapEditorLayout.FloorList(WindowWidth, WindowHeight, _floors.Count, _floorScrollLine,
        _settings.FloorRowFraction, _settings.FloorScrollBarFraction);

    /// <summary>The question box, its message and its buttons, while one is asked.</summary>
    private (Rectangle Panel, Rectangle Message, Rectangle[] Buttons) PromptLayout => MapEditorLayout.Prompt(
        WindowWidth, WindowHeight, _settings.PromptWidthFraction, _prompt?.Buttons.Length ?? 0);

    private float InfoTextSize => WindowHeight * _settings.InfoTextFraction;

    /// <summary>The component palette layout in the left column.</summary>
    private (List<PanelWidget> Widgets, int RowHeight) Palette => _tab != PaletteTab.Objects ? ([], 0) : MapEditorLayout.PanelWidgets(
        ObjectsArea, _settings.CompassPerRow, MapEditorLayout.Cell(GridArea, _gridCells, 0, 0).Width,
        _settings.CompassBoxSide, _settings.CompassBoxGap, _settings.VisibleDoorIconSide);

    /// <summary>The space for the palette's tabs, tools and tiles, and for the options under the tabs.</summary>
    private Rectangle OptionsSpace => MapEditorLayout.OptionsArea(WindowWidth, WindowHeight, _settings.FloorRowFraction);

    /// <summary>Where the palette's parts are for the tab shown.</summary>
    private PaletteLayout PaletteNow => _palette.Layout(OptionsSpace, _tab, _palette.TilesOf(_tab).Count, FloorBar.Plus.Height);

    /// <summary>The space the options of the objects tab take, under the tabs.</summary>
    private Rectangle ObjectsArea
    {
        get
        {
            Rectangle space = OptionsSpace;
            int below = PaletteNow.Below;
            return new Rectangle(space.X, below, space.Width, Math.Max(1, space.Bottom - below));
        }
    }

    /// <summary>The tile picked on the tab shown, if it is a tile tab.</summary>
    private FloorTile? Brush => _tab switch { PaletteTab.Floor => _floorBrush, PaletteTab.Ceiling => _ceilingBrush, PaletteTab.Walls => _wallBrush, _ => null };

    /// <summary>Whether a tool other than select is in use, so a click on the grid paints instead of selecting.</summary>
    private bool ToolActive => _tab != PaletteTab.Objects && _tool switch
    {
        PaintTool.Select => false,
        PaintTool.Erase or PaintTool.Pick => true,
        _ => Brush is not null,
    };

    /// <summary>Whether a tool is in use or a rectangle is being dragged out.</summary>
    private bool Brushing => ToolActive || _rectFrom is not null;

    /// <summary>The height of a line of options, tall enough for a compass.</summary>
    private int ComponentRowHeight => Math.Max(28, _settings.CompassBoxSide + 8);

    private List<PanelWidget> ComponentOptions => _selected is not null && _component is { } component
        ? MapEditorLayout.ComponentOptions(component, RightColumn.Body, ComponentRowHeight, _settings.Text.Sides)
        : [];

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input)
    {
        IScene stay = UpdateHere(elapsed, input);
        return _closing ? _close() : stay;
    }

    /// <summary>Handles one update while the editor stays on screen: the tutorial, questions, keys, clicks, drags and typing.</summary>
    /// <param name="elapsed">The time since the last update.</param>
    /// <param name="input">The player's input.</param>
    /// <returns>This screen.</returns>
    private IScene UpdateHere(TimeSpan elapsed, SceneInput input)
    {
        _pointer = input.Pointer;
        _time += elapsed.TotalSeconds;
        KeyboardState keyboard = Keyboard.GetState();
        if (_tutorial.IsActive)
        {
            _tutorial.Update(elapsed, input, new Rectangle(0, 0, WindowWidth, WindowHeight));
            _keyboardBefore = keyboard;
            return this;
        }

        // A floor changes only by a click or by typing, so only then is it worth comparing the floors with their files.
        bool mayChange = input.Clicked || _focus is not null;
        bool watching = input.Clicked || input.Held || _focus is not null || keyboard != _keyboardBefore || _histories.Values.Any(history => history.IsOpen);
        try
        {
            if (_prompt is not null)
            {
                if (input.QuitPressed)
                    _prompt = null;
                else if (input.Clicked)
                    ClickPrompt();

                return this;
            }

            if (_insert is not null)
            {
                UpdateInsert(elapsed, input);
                return this;
            }

            if (input.QuitPressed)
            {
                if (_dropdownOpen)
                    _dropdownOpen = false;
                else if (_floorsOpen)
                    _floorsOpen = false;
                else if (_focus is not null)
                    _focus = null;
                else if (_pending is not null)
                    _pending = null;
                else if (_adding != InspectorAddState.Closed)
                    _adding = InspectorAddState.Closed;
                else if (_pairFrom is not null)
                    _pairFrom = null;
                else if (_keyFrom is not null)
                    _keyFrom = null;
                else if (Brushing)
                    StopBrushing();
                else if (_component is not null)
                    CloseComponent();
                else if (_selected is not null)
                    Deselect();
                else
                    GuardUnsaved(() => _closing = true);
                _pairFrom = null;
                _keyFrom = null;

                return this;
            }

            if (_focus is not null)
                Type(elapsed, input, keyboard);
            else if (Shortcut(keyboard))
            {
                // Undo, redo and the tool keys.
            }
            else if (KeyPressed(keyboard, Keys.Delete) || KeyPressed(keyboard, Keys.Back))
                AskToClear();
            ScrollFloors(input);
            ZoomGrid(input);
            PanGrid(input);
            if (input.Clicked)
                Click();
            PaintDrag(input);
        }
        finally
        {
            _keyboardBefore = keyboard;
            if (watching && _editor is not null)
            {
                bool busy = input.Held || _focus is not null;
                (_histories.TryGetValue(_loadedFile ?? "", out FloorHistory? history) ? history : null)?.Observe(_editor, !busy);
                mayChange = true;
            }

            if (mayChange)
                _canSave = _edits.Changed().Count > 0;
        }

        return this;
    }

    /// <summary>Acts on a click when no question is asked: a button, an option, or a grid cell.</summary>
    private void Click()
    {
        BoardDiagnostics.Say($"editor click at {_pointer}, viewport {WindowWidth}x{WindowHeight}, component {_component?.Icon?.Key}, selected {_selected}, entrance options {ShowsEntranceOptions}");
        if (_dropdownOpen)
        {
            ClickDropdown();
            return;
        }

        // A click on "+" or "-" while the list is open closes the list and presses the button, not just closes the list.
        if (_floorsOpen && !(FloorList.Area.Contains(_pointer) || FloorList.Track.Contains(_pointer)) && (PlusHit.Contains(_pointer) || MinusHit.Contains(_pointer)))
            _floorsOpen = false;

        if (_floorsOpen)
        {
            ClickFloorList();
            return;
        }

        if (FloorBar.Save.Contains(_pointer))
        {
            _focus = null;
            if (_canSave)
                AskToSave();
        }
        else if (HelpButton.Contains(_pointer))
        {
            _focus = null;
            _tutorial.Open();
        }
        else if (CloseButton.Contains(_pointer))
        {
            _focus = null;
            GuardUnsaved(() => _closing = true);
        }
        else if (ClickFloorBar() || ClickFloorTabs())
        {
            _focus = null;
        }
        else if (ClickPalette() || ClickInspector() || ClickComponent() || ClickComponentOption() || ClickDoorOptions() || ClickEntranceOptions())
        {
            return;
        }
        else if (_view.CellAt(GridArea, _pointer) is { } at)
        {
            if (_pending is { } pending)
                ResolvePending(pending, at.Column, at.Row);
            else if (Brushing)
                StartPainting(at.Column, at.Row);
            else
                ClickGrid(at.Column, at.Row);
        }
        else
        {
            _focus = null;
        }
    }

    /// <summary>Whether the inspector shows: a cell is selected and no option of the old palette is picked.</summary>
    private bool Inspecting => _editor is not null && _selected is not null && _component is null;

    /// <summary>The space the inspector fills: the right column, from its heading down.</summary>
    private Rectangle InspectorBody
    {
        get
        {
            (Rectangle title, _, Rectangle body) = RightColumn;
            return new Rectangle(body.X, title.Y, body.Width, Math.Max(1, body.Bottom - title.Y));
        }
    }

    /// <summary>The objects of the selected cell.</summary>
    private List<InspectedObject> CellObjects =>
        _editor is { } editor && _selected is { } cell ? FloorObjectEdits.At(editor.ToFile(), cell.X, cell.Y) : [];

    /// <summary>The inspector's rows, as laid out now.</summary>
    private List<InspectorRow> InspectorRows => !Inspecting ? [] : MapEditorInspector.Build(InspectorBody, ComponentRowHeight, _editor!,
        _selected!.Value.X, _selected.Value.Y, _data.FloorRegistry, CellObjects, _adding, _addType, _settings.Inspector, _settings.Text.Sides, MobLabel);

    /// <inheritdoc/>
    public void Dispose()
    {
        _oakDoor.Dispose();
        _steelDoor.Dispose();
        _sprites.Dispose();
        _rounded.Dispose();
        _art.Dispose();
        _font.Dispose();
        _controlFont.Dispose();
        _clipped.Dispose();
    }
}
