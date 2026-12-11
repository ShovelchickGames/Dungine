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
/// AppData/DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json.
/// </summary>
internal sealed class MapEditorScene : IScene
{
    private const string SettingsFile = "Genre/DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json";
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

    /// <summary>The question Esc and the window's Close button ask here, a name in Game/Dialog.json.</summary>
    public string Question => _settings.Question;

    /// <inheritdoc/>
    public bool ResizableWindow => true;

    /// <inheritdoc/>
    public Point? OwnWindowSize => new Point(_settings.WindowWidth, _settings.WindowHeight);

    /// <inheritdoc/>
    public bool ClosesOnQuit => _tutorial.IsActive || Asking || _component is not null || _dropdownOpen || _floorsOpen || _focus is not null || _pairFrom is not null || _keyFrom is not null || _selected is not null || Brushing || _pending is not null || _adding != InspectorAddState.Closed || _edits.Changed().Count > 0;

    /// <summary>Whether a question is on screen, which takes every click until it is answered.</summary>
    private bool Asking => _prompt is not null || _insert is not null;

    private InsertPopupLayout InsertLayout => MapEditorLayout.InsertPopup(WindowWidth, WindowHeight);

    /// <summary>The right column's heading, the line under it and the space for what is below.</summary>
    private (Rectangle Title, Rectangle Rule, Rectangle Body) RightColumn => MapEditorLayout.RightColumn(
        WindowWidth, WindowHeight, GridArea.Right + _settings.GridNumberMargin + _settings.ColumnLineWidth, _settings.ComponentsTextFraction);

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

    private int WindowWidth => _device.Viewport.Width;

    private int WindowHeight => _device.Viewport.Height;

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

    // The "+" and "-" are small, so a click a few pixels off still counts: their hit areas reach into the gaps beside them.
    private Rectangle PlusHit => new Rectangle(FloorBar.Plus.X - 2, FloorBar.Plus.Y - 3, FloorBar.Plus.Width + 4, FloorBar.Plus.Height + 6);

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

    /// <summary>A cell or side an object is waiting to be told, once the next click on the grid names it.</summary>
    /// <param name="Item">The object, as it is, or with the values it starts with if new.</param>
    /// <param name="Prop">The property the click gives.</param>
    /// <param name="Kind">Whether it is a cell or a side.</param>
    /// <param name="IsNew">Whether the object is not on the floor yet.</param>
    private sealed record PendingTarget(FloorObject Item, string Prop, FloorPropType Kind, bool IsNew);

    /// <summary>Acts on a click on the inspector's buttons, boxes and fields.</summary>
    /// <returns><see langword="true"/> if the click was on one.</returns>
    private bool ClickInspector()
    {
        if (!Inspecting || _editor is not { } editor || _selected is not { } cell)
            return false;

        List<InspectedObject> objects = CellObjects;
        FloorRegistry registry = _data.FloorRegistry;
        foreach (InspectorRow row in InspectorRows)
        {
            bool hit = row.Kind switch
            {
                InspectorKind.Check => row.Area.Contains(_pointer),
                InspectorKind.ObjectHeader => row.Button.Contains(_pointer),
                InspectorKind.Heading or InspectorKind.Info => false,
                _ => row.Button.Contains(_pointer),
            };
            if (!hit || !row.Enabled)
                continue;

            _focus = null;
            _label = "";
            FloorDocument floor = editor.ToFile();
            FloorObject? item = row.Object >= 0 ? objects[row.Object].Object : null;
            switch (row.Kind)
            {
                case InspectorKind.Add:
                    _adding = InspectorAddState.ChoosingType;
                    break;
                case InspectorKind.TypeChoice when registry.FindObject(row.Type) is { Entry.Placement: FloorPlacement.Side }:
                    _adding = InspectorAddState.ChoosingSide;
                    _addType = row.Type;
                    break;
                case InspectorKind.TypeChoice or InspectorKind.SideChoice:
                    AddObject(registry.FindObject(row.Type)!, cell, row.Side);
                    break;
                case InspectorKind.ObjectHeader:
                    ApplyObjects(FloorObjectEdits.Remove(floor, item!));
                    break;
                case InspectorKind.Check:
                    ApplyObjects(FloorObjectEdits.Replace(floor, item!, FloorObjectEdits.WithProp(item!, row.Prop, !row.On)));
                    break;
                case InspectorKind.Text:
                    _focus = $"{InspectorField}{row.Object}:{row.Prop}";
                    _buffer = row.Value;
                    break;
                case InspectorKind.Cycle:
                    ApplyObjects(FloorObjectEdits.Replace(floor, item!, FloorObjectEdits.WithProp(item!, row.Prop, NextChoice(item!, row.Prop))));
                    break;
                case InspectorKind.Pick:
                    FloorPropType kind = registry.FindObject(item!.Id)!.Entry.Props![row.Prop].Type;
                    _pending = new PendingTarget(item, row.Prop, kind, false);
                    _label = kind == FloorPropType.Edge ? _settings.Inspector.PickEdge : _settings.Inspector.PickCell;
                    break;
            }

            return true;
        }

        return false;
    }

    /// <summary>The value after an object's current one for an enum, or for the mob of a combat.</summary>
    /// <param name="item">The object.</param>
    /// <param name="prop">The property.</param>
    /// <returns>The next value, going round to the first.</returns>
    private object NextChoice(FloorObject item, string prop)
    {
        string[] values = prop == "mob"
            ? [FloorOptions.RandomMob, .. _mobs.Select(mob => mob.Id)]
            : _data.FloorRegistry.FindObject(item.Id)!.Entry.Props![prop].Values!;
        int at = Array.IndexOf(values, item.Get<string>(prop));
        return values[(at + 1) % values.Length];
    }

    /// <summary>Puts a new object of a type on the selected cell, or asks for the cell or side it needs first.</summary>
    /// <param name="type">The type.</param>
    /// <param name="cell">The cell.</param>
    /// <param name="side">The side, for an object that goes on one.</param>
    private void AddObject(FloorObjectType type, (int X, int Y) cell, Facing? side)
    {
        _adding = InspectorAddState.Closed;
        (FloorObject item, string? target, FloorPropType kind) = FloorObjectEdits.NewObject(type, cell.X, cell.Y, side);
        if (target is not null)
        {
            _pending = new PendingTarget(item, target, kind, true);
            _label = kind == FloorPropType.Edge ? _settings.Inspector.PickEdge : _settings.Inspector.PickCell;
            return;
        }

        ApplyObjects(FloorObjectEdits.Add(_editor!.ToFile(), item, _data.FloorRegistry), true);
    }

    /// <summary>Gives a waiting object the cell or side clicked, and puts it on the floor if it is new.</summary>
    /// <param name="pending">The object and the property.</param>
    /// <param name="column">The grid column clicked.</param>
    /// <param name="row">The grid row clicked.</param>
    private void ResolvePending(PendingTarget pending, int column, int row)
    {
        if (_editor is not { } editor)
            return;

        (int x, int y) = MapEditorLayout.FloorCell(_gridCells, editor.Width, editor.Height, column, row);
        if (!editor.InFloor(x, y))
            return;

        object value = pending.Kind == FloorPropType.Point
            ? new DungeonPoint(x, y)
            : DungeonEdgeMark.Of(x, y, NearestSide(_view.Cell(GridArea, column, row), _pointer));
        FloorObject changed = FloorObjectEdits.WithProp(pending.Item, pending.Prop, value);
        FloorDocument floor = editor.ToFile();
        _pending = null;
        ApplyObjects(pending.IsNew ? FloorObjectEdits.Add(floor, changed, _data.FloorRegistry) : FloorObjectEdits.Replace(floor, pending.Item, changed), pending.IsNew);
    }

    /// <summary>Changes the text of the inspector's field being typed in.</summary>
    private void EditInspectorText()
    {
        string[] parts = (_focus ?? "").Split(':', 3);
        List<InspectedObject> objects = CellObjects;
        if (_editor is not { } editor || parts.Length != 3 || !int.TryParse(parts[1], out int index) || index < 0 || index >= objects.Count)
            return;

        FloorObject item = objects[index].Object;
        FloorPropType kind = _data.FloorRegistry.FindObject(item.Id)!.Entry.Props![parts[2]].Type;
        object value = _buffer;
        if (kind == FloorPropType.Int)
        {
            if (!int.TryParse(_buffer, out int number))
                return;

            value = number;
        }

        ApplyObjects(FloorObjectEdits.Replace(editor.ToFile(), item, FloorObjectEdits.WithProp(item, parts[2], value)));
    }

    /// <summary>Makes a changed floor file the floor on the grid, if the registry's rules allow it.</summary>
    /// <param name="after">The floor as it would be.</param>
    /// <param name="adds">Whether the change adds an object, which is refused if reading the floor back drops it.</param>
    /// <returns>Whether the change was made; if not, the label says why.</returns>
    private bool ApplyObjects(FloorDocument after, bool adds = false)
    {
        if (_editor is not { } editor || _loadedFile is not { } file)
            return false;

        FloorDocument before = editor.ToFile();
        if (FloorObjectEdits.Problem(before, after, _data.FloorRegistry) is { } problem)
        {
            _label = problem.ToUpperInvariant();
            return false;
        }

        FloorEditor next = FloorEditor.From(after, _data.FloorRegistry);
        if (adds && next.ToFile().Objects.Length <= before.Objects.Length)
        {
            _label = _settings.Text.Refused;
            return false;
        }

        _edits.Replace(file, next);
        _editor = next;
        _label = "";
        return true;
    }

    /// <summary>Draws the inspector.</summary>
    private void DrawInspector()
    {
        float size = ComponentRowHeight * _settings.PanelTextFraction;
        foreach (InspectorRow row in InspectorRows)
        {
            float textTop = row.Area.Center.Y - size * _font.LineHeightFraction / 2;
            Color dim = _settings.LeftColumnTextColor * (row.Enabled ? 1f : 0.4f);
            switch (row.Kind)
            {
                case InspectorKind.Heading:
                    _font.DrawLeft(_sprites, row.Label, new Vector2(row.Area.X, textTop), size * 1.1f, _settings.LeftColumnTextColor, row.Area.Width);
                    _art.Rect(_sprites, new Rectangle(row.Area.X, row.Area.Bottom - 1, row.Area.Width, 2), _settings.IconOutlineColor);
                    break;
                case InspectorKind.Info:
                    _font.DrawLeft(_sprites, row.Label, new Vector2(row.Area.X, textTop), size, dim * 0.75f, row.Area.Width * 2 / 5);
                    _font.DrawLeft(_sprites, row.Value, new Vector2(row.Area.X + row.Area.Width * 2 / 5, textTop), size, dim, row.Area.Width * 3 / 5);
                    break;
                case InspectorKind.ObjectHeader:
                    _font.DrawLeft(_sprites, row.Label.ToUpperInvariant(), new Vector2(row.Area.X, textTop), size, dim, row.Area.Width - row.Button.Width - 4);
                    DrawInspectorButton(row.Button, "x", true);
                    break;
                case InspectorKind.Check:
                    if (row.On)
                        _rounded.Fill(_sprites, row.Button, 0, _settings.CheckColor);
                    _rounded.Outline(_sprites, row.Button, 0, 1, _settings.ButtonBorderColor);
                    _font.DrawLeft(_sprites, row.Label, new Vector2(row.Button.Right + 7, textTop), size, dim, row.Area.Right - row.Button.Right - 7);
                    break;
                case InspectorKind.Text:
                    bool focused = _focus == $"{InspectorField}{row.Object}:{row.Prop}";
                    _font.DrawLeft(_sprites, row.Label, new Vector2(row.Area.X, textTop), size, dim, row.Button.X - row.Area.X - 4);
                    Rectangle field = Inset(row.Button);
                    _rounded.Fill(_sprites, field, 0, focused ? _settings.FocusColor : _settings.TextBoxColor);
                    _rounded.Outline(_sprites, field, 0, 1, _settings.ButtonBorderColor);
                    _font.DrawLeft(_sprites, focused ? _buffer + "_" : row.Value, new Vector2(field.X + 3, textTop), size, _settings.TextColor, field.Width - 6);
                    if (focused)
                        DrawGlow(field);
                    break;
                case InspectorKind.Cycle or InspectorKind.Pick:
                    _font.DrawLeft(_sprites, row.Label, new Vector2(row.Area.X, textTop), size, dim, row.Button.X - row.Area.X - 4);
                    bool waiting = _pending is { } pending && pending.Prop == row.Prop && !pending.IsNew;
                    DrawInspectorButton(Inset(row.Button), row.Value.ToUpperInvariant(), true, waiting);
                    break;
                case InspectorKind.Add:
                    DrawInspectorButton(row.Button, row.Label, true);
                    break;
                case InspectorKind.TypeChoice or InspectorKind.SideChoice:
                    DrawInspectorButton(row.Button, row.Label, row.Enabled);
                    break;
            }
        }
    }

    private static Rectangle Inset(Rectangle area) => new(area.X + 1, area.Y + 2, Math.Max(1, area.Width - 2), Math.Max(1, area.Height - 4));

    /// <summary>Draws a button of the inspector, lighter under the pointer.</summary>
    /// <param name="area">The button.</param>
    /// <param name="words">The words on it.</param>
    /// <param name="enabled">Whether it works.</param>
    /// <param name="chosen">Whether it is the one being answered.</param>
    private void DrawInspectorButton(Rectangle area, string words, bool enabled, bool chosen = false)
    {
        Color fill = chosen ? _settings.FocusColor : !enabled ? _settings.ControlColor * 0.4f : !Asking && area.Contains(_pointer) ? _settings.ControlHoverColor : _settings.ControlColor;
        _rounded.Fill(_sprites, area, 3, fill);
        _controlFont.DrawMiddle(_sprites, words, area.Center.ToVector2(), area.Height * _settings.ControlTextFraction,
            _settings.ControlTextColor * (enabled ? 1f : 0.45f), area.Width - 6);
    }

    /// <summary>Acts on a click on the palette's tabs, tools, buttons and tiles.</summary>
    /// <returns><see langword="true"/> if the click was on one.</returns>
    private bool ClickPalette()
    {
        PaletteLayout layout = PaletteNow;
        int tab = Array.FindIndex(layout.Tabs, area => area.Contains(_pointer));
        int tool = Array.FindIndex(layout.Tools, area => area.Contains(_pointer));
        int action = Array.FindIndex(layout.Actions, area => area.Contains(_pointer));
        int swatch = Array.FindIndex(layout.Swatches, area => area.Contains(_pointer));
        if (tab < 0 && tool < 0 && action < 0 && swatch < 0)
            return false;

        _focus = null;
        _label = "";
        if (tab >= 0)
        {
            CloseComponent();
            StopBrushing();
            _tab = (PaletteTab)tab;
        }
        else if (action >= 0)
        {
            if (action == 0)
                Undo();
            else
                Redo();
        }
        else if (tool >= 0)
        {
            StopBrushing();
            _tool = (PaintTool)tool;
        }
        else
        {
            // Picking the tile that is picked puts it down again.
            FloorTile tile = _palette.TilesOf(_tab)[swatch];
            bool paints = _tool is PaintTool.Paint or PaintTool.Rect or PaintTool.Fill;
            bool putDown = Brush?.Id == tile.Id && paints;
            SetBrush(putDown ? null : tile);
            _tool = putDown ? PaintTool.Select : paints ? _tool : PaintTool.Paint;
        }

        return true;
    }

    /// <summary>Sets the tile picked on the tab shown.</summary>
    /// <param name="tile">The tile, or <see langword="null"/> for none.</param>
    private void SetBrush(FloorTile? tile)
    {
        switch (_tab)
        {
            case PaletteTab.Floor: _floorBrush = tile; break;
            case PaletteTab.Ceiling: _ceilingBrush = tile; break;
            case PaletteTab.Walls: _wallBrush = tile; break;
        }
    }

    /// <summary>Goes back to selecting squares and drops a rectangle half dragged. The tiles picked stay picked.</summary>
    private void StopBrushing()
    {
        _tool = PaintTool.Select;
        _painting = false;
        _lastPainted = null;
        _lastEdge = null;
        _rectFrom = null;
        _rectTo = null;
    }

    /// <summary>Uses the tool on the square clicked; paint and erase go on while the button is held, a rectangle is finished when it is let go.</summary>
    /// <param name="column">The grid column.</param>
    /// <param name="row">The grid row.</param>
    private void StartPainting(int column, int row)
    {
        _focus = null;
        if (_editor is not { } editor)
            return;

        (int x, int y) = MapEditorLayout.FloorCell(_gridCells, editor.Width, editor.Height, column, row);
        if (!editor.InFloor(x, y))
            return;

        Facing side = NearestSide(_view.Cell(GridArea, column, row), _pointer);
        switch (_tool)
        {
            case PaintTool.Pick:
                PickUp(editor, x, y, side);
                break;
            case PaintTool.Fill when _tab == PaletteTab.Walls:
                _label = _settings.Palette.FillNotForWalls;
                break;
            case PaintTool.Fill:
                int filled = _tab == PaletteTab.Floor ? editor.FillFloor(x, y, Brush!) : editor.FillCeiling(x, y, Brush!);
                _label = filled > 0 ? "" : _settings.Text.Refused;
                break;
            case PaintTool.Rect:
                _painting = true;
                _rectFrom = _rectTo = (x, y);
                break;
            default:
                _painting = true;
                _lastPainted = (x, y);
                _lastEdge = (x, y, side);
                PaintSquare(editor, x, y, side);
                break;
        }
    }

    /// <summary>Takes the tile of a square, or of the side of it nearest the pointer on the walls tab, as the tile to paint with.</summary>
    /// <param name="editor">The floor.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side nearest the pointer.</param>
    private void PickUp(FloorEditor editor, int x, int y, Facing side)
    {
        SetBrush(_tab switch
        {
            PaletteTab.Floor => editor.TileAt(x, y),
            PaletteTab.Ceiling => editor.CeilingTileAt(x, y),
            _ => editor.EdgeTileAt(x, y, side),
        });
        _tool = PaintTool.Paint;
    }

    /// <summary>
    /// Follows a drag with the left button held after a click that began on the grid: paints each square the pointer crosses
    /// (or each side it comes near on the walls tab), stretches the rectangle, and finishes the rectangle when the button is let go.
    /// </summary>
    /// <param name="input">The player's input.</param>
    private void PaintDrag(SceneInput input)
    {
        if (!input.Held)
        {
            if (_rectFrom is { } corner && _rectTo is { } opposite && _editor is { } floor)
                FinishRectangle(floor, corner, opposite);

            _painting = false;
            _lastPainted = null;
            _lastEdge = null;
            _rectFrom = null;
            _rectTo = null;
            return;
        }

        if (!_painting || !Brushing || _editor is not { } editor || _view.CellAt(GridArea, _pointer) is not { } at)
            return;

        (int toX, int toY) = MapEditorLayout.FloorCell(_gridCells, editor.Width, editor.Height, at.Column, at.Row);
        if (!editor.InFloor(toX, toY))
            return;

        if (_tool == PaintTool.Rect)
        {
            _rectTo = (toX, toY);
            return;
        }

        if (_tab == PaletteTab.Walls)
        {
            Facing side = NearestSide(_view.Cell(GridArea, at.Column, at.Row), _pointer);
            if (_lastEdge != (toX, toY, side))
            {
                _lastEdge = (toX, toY, side);
                PaintSquare(editor, toX, toY, side);
            }

            return;
        }

        if (_lastPainted is not { } from || (toX, toY) == from)
            return;

        // A fast drag skips squares between updates, so the line between is filled in.
        int steps = Math.Max(Math.Abs(toX - from.X), Math.Abs(toY - from.Y));
        for (int i = 1; i <= steps; i++)
        {
            int x = from.X + (int)MathF.Round((toX - from.X) * (float)i / steps);
            int y = from.Y + (int)MathF.Round((toY - from.Y) * (float)i / steps);
            PaintSquare(editor, x, y, Facing.North);
        }

        _lastPainted = (toX, toY);
    }

    /// <summary>Applies the paint or erase tool to a square of the layer on show, or to one side of it on the walls tab.</summary>
    /// <param name="editor">The floor.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side, for the walls tab.</param>
    private void PaintSquare(FloorEditor editor, int x, int y, Facing side)
    {
        bool done = (_tab, _tool) switch
        {
            (PaletteTab.Floor, PaintTool.Paint) => Brush is { } tile && editor.SetFloorTile(x, y, tile),
            (PaletteTab.Floor, PaintTool.Erase) => editor.EraseFloorTile(x, y),
            (PaletteTab.Ceiling, PaintTool.Paint) => Brush is { } tile && editor.SetCeilingTile(x, y, tile),
            (PaletteTab.Ceiling, PaintTool.Erase) => editor.EraseCeilingTile(x, y),
            (PaletteTab.Walls, PaintTool.Paint) => Brush is { } tile && editor.SetEdgeTile(x, y, side, tile),
            (PaletteTab.Walls, PaintTool.Erase) => editor.EraseEdgeTile(x, y, side),
            _ => true,
        };
        _label = done ? "" : _settings.Text.Refused;
    }

    /// <summary>Puts the tile on the rectangle dragged out: every square for the floor and ceiling, the outline for walls and doors.</summary>
    /// <param name="editor">The floor.</param>
    /// <param name="from">The square the drag began on.</param>
    /// <param name="to">The square it ended on.</param>
    private void FinishRectangle(FloorEditor editor, (int X, int Y) from, (int X, int Y) to)
    {
        if (Brush is not { } tile)
            return;

        (int left, int right) = (Math.Min(from.X, to.X), Math.Max(from.X, to.X));
        (int top, int bottom) = (Math.Min(from.Y, to.Y), Math.Max(from.Y, to.Y));
        bool all = true;
        if (_tab == PaletteTab.Walls)
            all = editor.OutlineRoom(left, top, right, bottom, tile);
        else
        {
            for (int y = top; y <= bottom; y++)
            {
                for (int x = left; x <= right; x++)
                    all &= _tab == PaletteTab.Floor ? editor.SetFloorTile(x, y, tile) : editor.SetCeilingTile(x, y, tile);
            }
        }

        _label = all ? "" : _settings.Text.Refused;
    }

    /// <summary>The history of the floor on the grid, made when first wanted.</summary>
    private FloorHistory? History
    {
        get
        {
            if (_loadedFile is not { } file || _editor is not { } editor)
                return null;

            if (!_histories.TryGetValue(file, out FloorHistory? history))
                _histories[file] = history = new FloorHistory(editor.ToFile());

            return history;
        }
    }

    /// <summary>Goes back a step on the floor on the grid.</summary>
    private void Undo() => StepHistory(redo: false);

    /// <summary>Goes forward a step that was undone.</summary>
    private void Redo() => StepHistory(redo: true);

    private void StepHistory(bool redo)
    {
        if (History is not { } history || _editor is not { } editor || _loadedFile is not { } file)
            return;

        history.Observe(editor, true);
        FloorDocument? step = redo ? history.Redo(editor.ToFile()) : history.Undo(editor.ToFile());
        if (step is null)
        {
            _label = _settings.Palette.NothingToUndo;
            return;
        }

        FloorEditor restored = FloorEditor.From(step, _data.FloorRegistry);
        _edits.Replace(file, restored);
        _editor = restored;
        history.Resync(restored);
        StopBrushing();
        Deselect();
        _label = "";
        _canSave = _edits.Changed().Count > 0;
    }

    /// <summary>Acts on the keys that undo, redo and pick a tool, when nothing is being typed.</summary>
    /// <param name="keyboard">The keyboard now.</param>
    /// <returns><see langword="true"/> if a key was used.</returns>
    private bool Shortcut(KeyboardState keyboard)
    {
        bool command = keyboard.IsKeyDown(Keys.LeftControl) || keyboard.IsKeyDown(Keys.RightControl)
            || keyboard.IsKeyDown(Keys.LeftWindows) || keyboard.IsKeyDown(Keys.RightWindows);
        bool shift = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);
        if (command)
        {
            if (KeyPressed(keyboard, Keys.Z))
            {
                StepHistory(redo: shift);
                return true;
            }

            if (KeyPressed(keyboard, Keys.Y))
            {
                StepHistory(redo: true);
                return true;
            }

            return false;
        }

        if (_tab == PaletteTab.Objects || _painting)
            return false;

        (Keys Key, PaintTool Tool)[] keys =
        [
            (Keys.S, PaintTool.Select), (Keys.P, PaintTool.Paint), (Keys.E, PaintTool.Erase),
            (Keys.R, PaintTool.Rect), (Keys.F, PaintTool.Fill), (Keys.I, PaintTool.Pick),
        ];
        foreach ((Keys key, PaintTool tool) in keys)
        {
            if (KeyPressed(keyboard, key))
            {
                StopBrushing();
                _tool = tool;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Selects a square or finishes an in-progress teleporter or key link.
    /// </summary>
    /// <param name="column">The grid column.</param>
    /// <param name="row">The grid row.</param>
    private void ClickGrid(int column, int row)
    {
        _focus = null;
        if (_editor is not { } editor)
            return;

        (int x, int y) = MapEditorLayout.FloorCell(_gridCells, editor.Width, editor.Height, column, row);
        if (_pairFrom is { } first)
        {
            // The second square: the two become a teleporter. Clicking the first square again, or a square that cannot be one, cancels.
            _pairFrom = null;
            if ((x, y) != first && editor.InFloor(x, y) && !editor.Pair(first.X, first.Y, x, y))
                _label = _settings.Text.Refused;
            _selected = editor.InFloor(x, y) ? (x, y) : first;
        }
        else if (_keyFrom is { } key)
        {
            // The door: the side of the clicked square nearest the pointer, if that side is a door.
            Facing side = NearestSide(_view.Cell(GridArea, column, row), _pointer);
            if (editor.LinkKey(key.X, key.Y, x, y, side))
            {
                _keyFrom = null;
                _selected = key;
            }
            else
                _label = _settings.Text.NotADoor;
        }
        else if (!editor.InFloor(x, y))
        {
            Deselect();
        }
        else if (_selected == (x, y))
        {
            Deselect();
        }
        else
        {
            _selected = (x, y);
            _doorSide = null;
            _adding = InspectorAddState.Closed;
        }
    }

    /// <summary>Deselects the square and clears its component controls.</summary>
    private void Deselect()
    {
        _selected = null;
        _adding = InspectorAddState.Closed;
        _pending = null;
        CloseComponent();
    }

    /// <summary>Closes the component controls and cancels an unfinished placement.</summary>
    private void CloseComponent()
    {
        _component = null;
        _doorSide = null;
        _focus = null;
        _pairFrom = null;
        _keyFrom = null;
    }

    /// <summary>Selects a palette icon. Placement happens through the controls on the right.</summary>
    private bool ClickComponent()
    {
        PanelWidget? hit = Palette.Widgets.FirstOrDefault(widget =>
            widget.Kind == PanelWidgetKind.Icon && widget.Area.Contains(_pointer));
        if (hit is null)
            return false;

        if (_editor is not null && _selected is not null)
        {
            bool close = _component?.Icon?.Key == hit.Icon!.Key;
            CloseComponent();
            _label = "";
            if (!close)
                _component = hit;
        }

        return true;
    }

    /// <summary>Applies an option for the component to the selected square.</summary>
    private bool ClickComponentOption()
    {
        if (_selected is not { } cell ||
            ComponentOptions.FirstOrDefault(widget => widget.Area.Contains(_pointer)) is not { } hit)
            return false;

        _label = "";
        if (hit.Kind == PanelWidgetKind.Text)
        {
            if (ShowsAsSet(hit.Option))
                Focus(hit.Option, cell);
        }
        else
            ChangeSelected(hit, cell);
        return true;
    }

    /// <summary>Changes the selected square with the option clicked.</summary>
    /// <param name="hit">The widget clicked.</param>
    /// <param name="cell">The selected square.</param>
    private void ChangeSelected(PanelWidget hit, (int X, int Y) cell)
    {
        FloorEditor editor = _editor!;
        if (hit.Option == FloorOptions.Teleporter)
        {
            // Cut a teleporter the cell has; otherwise start one here, or cancel the one being started.
            _focus = null;
            if (editor.IsOn(FloorOptions.Teleporter, cell.X, cell.Y))
                editor.Toggle(FloorOptions.Teleporter, cell.X, cell.Y);
            else
                _pairFrom = _pairFrom is null ? cell : null;
        }
        else if (hit.Option == FloorOptions.Key)
        {
            // Placing a key asks for its door next; clicking the icon again while waiting cancels, and on a key it takes the key away.
            _focus = null;
            if (_keyFrom is not null)
                _keyFrom = null;
            else if (editor.IsOn(FloorOptions.Key, cell.X, cell.Y))
                editor.Toggle(FloorOptions.Key, cell.X, cell.Y);
            else if (editor.Toggle(FloorOptions.Key, cell.X, cell.Y))
                _keyFrom = cell;
            else
                _label = _settings.Text.Refused;
        }
        else if (hit.Kind == PanelWidgetKind.Choice)
        {
            _focus = null;
            _dropdownOpen = true;
        }
        else if (!editor.Toggle(hit.Option, cell.X, cell.Y))
        {
            _label = _settings.Text.Refused;
            _focus = null;
        }
        else if (FloorOptions.WithText.Contains(hit.Option) && editor.IsOn(hit.Option, cell.X, cell.Y))
        {
            Focus(hit.Option, cell);
        }
        else
        {
            _focus = null;
        }
    }

    /// <summary>Changes the chosen sides or the style of visible two-way doors.</summary>
    /// <returns><see langword="true"/> if the click was on them.</returns>
    private bool ClickDoorOptions()
    {
        if (!ShowsDoorOptions || !DoorOptions.Area.Contains(_pointer))
            return false;

        DoorOptionsLayout layout = DoorOptions;
        _focus = null;
        if (_editor is not { } editor || _selected is not { } cell)
            return true;

        foreach (DoorStyleOptions row in layout.Styles)
        {
            int index = Array.FindIndex(row.Boxes, box => box.Contains(_pointer));
            if (index < 0)
                continue;

            Facing side = (Facing)index;
            _label = "";
            bool same = editor.EdgeAt(cell.X, cell.Y, side) == DungeonEdge.Door
                && !editor.IsHidden(cell.X, cell.Y, side) && editor.DoorStyleAt(cell.X, cell.Y, side) == row.Style;
            if (same && _doorSide == side)
            {
                editor.Toggle(FloorOptions.ForSide(FloorOptions.VisibleDoor, side), cell.X, cell.Y);
                _doorSide = null;
            }
            else if (same)
                _doorSide = side;
            else
            {
                bool visible = editor.EdgeAt(cell.X, cell.Y, side) == DungeonEdge.Door && !editor.IsHidden(cell.X, cell.Y, side);
                if (visible)
                {
                    editor.SetDoorStyle(cell.X, cell.Y, side, row.Style);
                    _doorSide = side;
                }
                else if (editor.Toggle(FloorOptions.ForSide(FloorOptions.VisibleDoor, side), cell.X, cell.Y, row.Style))
                    _doorSide = side;
                else
                    _label = _settings.Text.Refused;
            }
            return true;
        }

        if (DoorFace is not { } face)
            return true;

        DoorDetails details = editor.DetailsAt(face);
        if (layout.LeftTorch.Contains(_pointer))
            editor.SetDoorDetails(face, details with { LeftTorch = !details.LeftTorch });
        else if (layout.RightTorch.Contains(_pointer))
            editor.SetDoorDetails(face, details with { RightTorch = !details.RightTorch });
        else if (layout.Inward.Contains(_pointer))
            editor.SetDoorDetails(face, details with { Opens = details.Opens == DoorDetails.Inward ? "" : DoorDetails.Inward });
        else if (layout.Outward.Contains(_pointer))
            editor.SetDoorDetails(face, details with { Opens = details.Opens == DoorDetails.Outward ? "" : DoorDetails.Outward });
        else if (layout.Writing.Contains(_pointer))
        {
            _focus = DoorWritingField;
            _buffer = details.Text;
        }
        else if (layout.Ink.Contains(_pointer))
        {
            _focus = DoorInkField;
            _buffer = details.Ink;
            _replaceDoorInk = true;
        }

        return true;
    }

    /// <summary>Turns a setting of the entrance on or off.</summary>
    /// <returns><see langword="true"/> if the click was on one.</returns>
    private bool ClickEntranceOptions()
    {
        if (!ShowsEntranceOptions)
            return false;

        // The words beside a box tick it too.
        int right = RightColumn.Body.Right;
        int index = Array.FindIndex(EntranceBoxes, box => MapEditorLayout.EntranceRow(box, right).Contains(_pointer));
        if (index < 0)
            return false;

        _focus = null;
        _editor!.Toggle((EntranceSetting)index);
        return true;
    }

    /// <summary>Whether the selected square has the option.</summary>
    /// <param name="option">The option's name.</param>
    /// <returns><see langword="true"/> if it shows as set.</returns>
    private bool ShowsAsSet(string option) =>
        _editor is not null && _selected is { } cell && _editor.IsOn(option, cell.X, cell.Y);

    /// <summary>The mob on the selected square.</summary>
    /// <returns>The mob, or <see langword="null"/> if the box has nothing to show.</returns>
    private string? ShownMob() =>
        _editor is not null && _selected is { } cell && _editor.IsOn(FloorOptions.Combat, cell.X, cell.Y)
            ? _editor.TextOf(FloorOptions.Combat, cell.X, cell.Y)
            : null;

    /// <summary>The list under a combat's box: a row for Random and one for each mob, kept inside the window.</summary>
    /// <returns>The list's area and the area of each row, or <see langword="null"/> if the options show no combat box.</returns>
    private (Rectangle Panel, Rectangle[] Rows)? DropdownLayout()
    {
        int rowHeight = ComponentRowHeight;
        if (ComponentOptions.FirstOrDefault(widget => widget.Kind == PanelWidgetKind.Choice) is not { } box)
            return null;

        int count = _mobs.Count + 1;
        int height = count * rowHeight;
        int top = box.Area.Bottom + height > WindowHeight ? Math.Max(0, WindowHeight - height) : box.Area.Bottom;
        var panel = new Rectangle(box.Area.X, top, box.Area.Width, height);
        return (panel, [.. Enumerable.Range(0, count).Select(i => new Rectangle(panel.X, panel.Y + i * rowHeight, panel.Width, rowHeight))]);
    }

    /// <summary>The words for a mob choice: <c>Random</c>, a mob's name, or the saved id itself if no mob has it.</summary>
    /// <param name="id">The saved choice.</param>
    /// <returns>The words to show.</returns>
    private string MobLabel(string id) => id == FloorOptions.RandomMob
        ? _settings.Text.Panel.Random
        : _mobs.FirstOrDefault(mob => mob.Id == id)?.Name.ToUpperInvariant() ?? id;

    /// <summary>Acts on a click while the list of mobs is open: a row picks that mob, a click anywhere else closes the list.</summary>
    private void ClickDropdown()
    {
        _dropdownOpen = false;
        if (DropdownLayout() is not { } layout)
            return;

        int index = Array.FindIndex(layout.Rows, row => row.Contains(_pointer));
        if (index < 0)
            return;

        string mob = index == 0 ? FloorOptions.RandomMob : _mobs[index - 1].Id;
        if (_editor is not { } editor || _selected is not { } cell)
            return;

        if (!ShowsAsSet(FloorOptions.Combat) && !editor.Toggle(FloorOptions.Combat, cell.X, cell.Y))
        {
            _label = _settings.Text.Refused;
            return;
        }
        editor.SetText(FloorOptions.Combat, cell.X, cell.Y, mob);
    }

    /// <summary>Starts typing in an option's text box.</summary>
    /// <param name="option">The option.</param>
    /// <param name="cell">The selected cell.</param>
    private void Focus(string option, (int X, int Y) cell)
    {
        _focus = option;
        _buffer = _editor!.TextOf(option, cell.X, cell.Y);
    }

    /// <summary>Takes the typed characters, Backspace and Enter into the text box being typed in.</summary>
    /// <param name="elapsed">Time since the previous update.</param>
    /// <param name="input">What was typed.</param>
    /// <param name="keyboard">The keyboard now.</param>
    private void Type(TimeSpan elapsed, SceneInput input, KeyboardState keyboard)
    {
        if (_focus is null || _editor is null || _selected is not { } cell)
            return;

        bool changed = false;
        bool editingInk = _focus == DoorInkField;
        foreach (char typed in input.Typed ?? "")
        {
            if (editingInk && !Uri.IsHexDigit(typed) && typed != '#')
                continue;
            if (editingInk && _replaceDoorInk)
            {
                _buffer = "";
                _replaceDoorInk = false;
            }
            if (_buffer.Length < (editingInk ? 7 : MaxTextLength))
            {
                _buffer += typed;
                changed = true;
            }
        }

        if (keyboard.IsKeyDown(Keys.Back))
        {
            bool delete;
            if (!_keyboardBefore.IsKeyDown(Keys.Back))
            {
                _backHeld = 0;
                _nextBackspace = BackspaceDelay;
                delete = true;
            }
            else
            {
                _backHeld += elapsed.TotalSeconds;
                delete = _backHeld >= _nextBackspace;
                if (delete)
                    _nextBackspace += BackspaceRepeat;
            }

            if (delete && _buffer.Length > 0)
            {
                _replaceDoorInk = false;
                _buffer = _buffer[..^1];
                changed = true;
            }
        }
        else
        {
            _backHeld = 0;
        }

        if (changed)
        {
            if (_focus.StartsWith(InspectorField, StringComparison.Ordinal))
            {
                EditInspectorText();
            }
            else if (_focus is DoorWritingField or DoorInkField)
            {
                if (DoorFace is { } face)
                {
                    DoorDetails details = _editor.DetailsAt(face);
                    _editor.SetDoorDetails(face, editingInk ? details with { Ink = _buffer } : details with { Text = _buffer });
                }
            }
            else
                _editor.SetText(_focus, cell.X, cell.Y, _buffer);
        }
        if (keyboard.IsKeyDown(Keys.Enter) && !_keyboardBefore.IsKeyDown(Keys.Enter))
            _focus = null;
    }

    /// <summary>Scrolls the open list of floors: a floor for each notch of the wheel over it, or with the scroll bar's drag.</summary>
    /// <param name="input">The player's input.</param>
    private void ScrollFloors(SceneInput input)
    {
        FloorListLayout list = FloorList;
        _draggingFloorScroll &= input.Held && _floorsOpen;
        if (_draggingFloorScroll)
            _floorScrollLine = list.LineAt(_pointer.Y);

        int notches = TakeNotches(ref _wheelTurned, _floorsOpen && list.Area.Contains(_pointer), input.ScrollDelta);
        if (notches != 0)
            _floorScrollLine = Math.Clamp(list.FirstLine - notches, 0, list.LastFirstLine);
    }

    /// <summary>Whether a key went down in this update.</summary>
    /// <param name="keyboard">The keyboard now.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> if it did.</returns>
    private bool KeyPressed(KeyboardState keyboard, Keys key) => keyboard.IsKeyDown(key) && !_keyboardBefore.IsKeyDown(key);

    /// <summary>Asks whether to remove everything from the selected square, if it holds anything.</summary>
    private void AskToClear()
    {
        if (_editor is not { } editor || _selected is not { } cell || _floorsOpen || _dropdownOpen || editor.IsBlank(cell.X, cell.Y))
            return;

        MapEditorPromptText words = _settings.Text.Prompt;
        _prompt = new Prompt(words.Clear.Replace("{0}", cell.X.ToString()).Replace("{1}", cell.Y.ToString()),
        [
            (words.Yes, () =>
            {
                _pairFrom = null;
                _keyFrom = null;
                editor.Clear(cell.X, cell.Y);
            }),
            (words.No, () => { }),
        ]);
    }

    /// <summary>Moves the zoomed grid while it is dragged with the right button.</summary>
    /// <param name="input">The player's input.</param>
    private void PanGrid(SceneInput input)
    {
        if (input.RightClicked && _view.IsZoomed && !_floorsOpen && !_dropdownOpen && GridArea.Contains(_pointer))
            _panning = (_pointer, _view);

        if (!input.RightHeld)
            _panning = null;
        else if (_panning is { } panning)
            _view = panning.View.Dragged(GridArea, panning.From, _pointer);
    }

    /// <summary>Zooms the grid with the wheel while the pointer is over it: forward in, back out.</summary>
    /// <param name="input">The player's input.</param>
    private void ZoomGrid(SceneInput input)
    {
        bool over = !_floorsOpen && !_dropdownOpen && GridArea.Contains(_pointer);
        int notches = TakeNotches(ref _zoomTurned, over, input.ScrollDelta);
        if (notches != 0)
            _view = _view.Zoom(GridArea, _pointer, notches, _settings.ZoomMinCells, _settings.ZoomStepCells);
    }

    /// <summary>Counts the whole notches the wheel has turned. A trackpad turns it a little at a time, so what is short of a notch is kept for the next update.</summary>
    /// <param name="turned">What has been turned and not yet counted.</param>
    /// <param name="over">Whether the pointer is over what the wheel works on; if not, nothing is kept.</param>
    /// <param name="delta">How far the wheel turned this update.</param>
    /// <returns>The notches, positive away from the player.</returns>
    private static int TakeNotches(ref int turned, bool over, int delta)
    {
        turned = over ? turned + delta : 0;
        int notches = turned / SceneInput.WheelNotch;
        turned -= notches * SceneInput.WheelNotch;
        return notches;
    }

    /// <summary>Where the floor on the grid is in the list, or -1.</summary>
    private int LoadedFloorIndex => _floors.FindIndex(floor => floor.File == _loadedFile);

    /// <summary>Acts on a click on the floor bar: the box opens the list of floors, "+" asks where to insert a floor and of what size, and "-" removes the chosen floor after a question.</summary>
    /// <returns><see langword="true"/> if the click was on the bar.</returns>
    private bool ClickFloorBar()
    {
        (_, Rectangle box, _, _) = FloorBar;
        MapEditorPromptText words = _settings.Text.Prompt;
        bool onPlus = PlusHit.Contains(_pointer), onMinus = MinusHit.Contains(_pointer);
        if (_floors.Count == 0 || !(onPlus || onMinus || box.Contains(_pointer)))
            return false;

        if (!onPlus && !onMinus)
        {
            _floorsOpen = true;
            _floorScrollLine = FloorList.FirstLineShowing(Math.Max(0, LoadedFloorIndex));
        }
        else if (onPlus && !FloorLibrary.HasRoom(_floors, _limits.MaxFloorNumber))
        {
            _label = _settings.Text.FloorLimit.Replace("{0}", _limits.MaxFloorNumber.ToString());
        }
        else if (onPlus && ChosenFloor is { } current)
        {
            _insert = new InsertQuestion(current, false, _limits.MaxFloorSize, _limits.MaxFloorSize);
        }
        else if (onMinus && CanRemoveFloor && ChosenFloor is { } doomed)
        {
            _prompt = new Prompt(words.Remove.Replace("{0}", FloorTitle(doomed)),
                [(words.Yes, () => GuardUnsaved(() => Remove(doomed))), (words.No, () => { })]);
        }

        return true;
    }

    /// <summary>Acts on a click on the floor tabs: a tab shows that floor, and a step button the floor before or after the one shown.</summary>
    /// <returns><see langword="true"/> if the click was on the strip.</returns>
    private bool ClickFloorTabs()
    {
        if (_floors.Count == 0)
            return false;

        FloorTabsLayout strip = FloorTabs;
        int target = -1;
        int tab = Array.FindIndex(strip.Tabs, area => area.Contains(_pointer));
        if (tab >= 0)
            target = strip.First + tab;
        else if (strip.Previous.Contains(_pointer))
            target = Math.Max(0, LoadedFloorIndex - 1);
        else if (strip.Next.Contains(_pointer))
            target = Math.Min(_floors.Count - 1, LoadedFloorIndex + 1);
        else
            return false;

        if (_floors[target].File != _loadedFile)
            LoadFile(_floors[target].File);

        return true;
    }

    /// <summary>Acts on a click while the list of floors is open: a name loads that floor, the scroll bar scrolls, and a click anywhere else closes the list.</summary>
    private void ClickFloorList()
    {
        FloorListLayout list = FloorList;
        if (list.Track.Contains(_pointer))
        {
            _draggingFloorScroll = true;
            _floorScrollLine = list.LineAt(_pointer.Y);
            return;
        }

        _floorsOpen = false;
        int index = Array.FindIndex(list.Rows, row => row.Contains(_pointer));
        if (index >= 0 && _floors[list.FirstFloor + index] is { } entry && entry.File != _loadedFile)
            LoadFile(entry.File);
    }

    /// <summary>Acts on a click while a question is asked: an answer does it, a click outside the box cancels.</summary>
    private void ClickPrompt()
    {
        if (_prompt is null)
            return;

        (Rectangle panel, _, Rectangle[] buttons) = PromptLayout;
        int index = Array.FindIndex(buttons, button => button.Contains(_pointer));
        if (index >= 0)
        {
            Action answer = _prompt.Buttons[index].Answer;
            _prompt = null;
            answer();
        }
        else if (!panel.Contains(_pointer))
        {
            _prompt = null;
        }
    }

    /// <summary>The numbers of floors, as the questions name them, such as "1, 3".</summary>
    /// <param name="files">The floors' files.</param>
    /// <returns>The numbers.</returns>
    private string Numbers(List<string> files) => string.Join(", ", files.Select(_edits.NumberOf));

    /// <summary>
    /// Does something that would lose the unsaved changes to floors, but first, if there are any, asks whether to save them,
    /// discard them or cancel.
    /// </summary>
    /// <param name="next">What to do once the changes are saved or discarded, or at once if there are none.</param>
    private void GuardUnsaved(Action next)
    {
        List<string> changed = _edits.Changed();
        if (changed.Count == 0)
        {
            next();
            return;
        }

        MapEditorPromptText words = _settings.Text.Prompt;
        _prompt = new Prompt(words.Unsaved.Replace("{0}", Numbers(changed)),
        [
            (words.Save, () => { if (SaveAll()) next(); }),
            (words.Discard, () => { _edits.Clear(); _histories.Clear(); next(); }),
            (words.Cancel, () => { }),
        ]);
    }

    /// <summary>Shows the floor with a number from the floors folder, or an empty grid if there is none.</summary>
    /// <param name="number">The floor's number.</param>
    private void Reopen(int? number)
    {
        FloorEntry? entry = number is { } wanted ? _floors.FirstOrDefault(floor => floor.Number == wanted) : null;
        if (entry is not null)
        {
            LoadFile(entry.File);
            return;
        }

        _editor = null;
        _loadedFile = null;
        Deselect();
        _label = "";
    }

    /// <summary>
    /// Acts on the box that inserts a floor: a tick box picks above or below, a triangle changes the width or height by one
    /// (and again and again while held), and Add floor inserts it. Cancel, Esc and a click outside the box close it.
    /// </summary>
    /// <param name="elapsed">Time since the previous update.</param>
    /// <param name="input">The player's input.</param>
    private void UpdateInsert(TimeSpan elapsed, SceneInput input)
    {
        InsertQuestion question = _insert!;
        InsertPopupLayout layout = InsertLayout;
        int width = layout.WidthUp.Contains(_pointer) ? 1 : layout.WidthDown.Contains(_pointer) ? -1 : 0;
        int height = layout.HeightUp.Contains(_pointer) ? 1 : layout.HeightDown.Contains(_pointer) ? -1 : 0;
        bool spin = false;
        if (input.Clicked)
        {
            _spinHeld = 0;
            _nextSpin = BackspaceDelay;
            spin = true;
        }
        else if (input.Held)
        {
            _spinHeld += elapsed.TotalSeconds;
            spin = _spinHeld >= _nextSpin;
            if (spin)
                _nextSpin += BackspaceRepeat * 2;
        }

        if (spin && (width != 0 || height != 0))
        {
            _insert = question with
            {
                Width = Math.Clamp(question.Width + width, 1, _limits.MaxFloorSize),
                Height = Math.Clamp(question.Height + height, 1, _limits.MaxFloorSize),
            };
        }
        else if (input.QuitPressed || input.Clicked && (layout.Cancel.Contains(_pointer) || !layout.Panel.Contains(_pointer)))
        {
            _insert = null;
        }
        else if (input.Clicked && (layout.Above.Contains(_pointer) || layout.Below.Contains(_pointer)))
        {
            _insert = question with { IsAbove = layout.Above.Contains(_pointer) };
        }
        else if (input.Clicked && layout.Add.Contains(_pointer))
        {
            _insert = null;
            GuardUnsaved(() => Insert(question));
        }
    }

    /// <summary>Inserts a blank floor above or below a floor, then shows again the floor that was on the grid.</summary>
    /// <param name="question">Where the floor goes and its size.</param>
    private void Insert(InsertQuestion question)
    {
        int after = question.IsAbove ? question.Floor.Number - 1 : question.Floor.Number;
        int? shown = _editor?.Number;
        try
        {
            _histories.Clear();
            FloorLibrary.Insert(_data, _floorsFolder, after, question.Width, question.Height, _limits);
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _label = $"{_settings.Text.Prompt.Failed} {problem.Message}";
        }

        _floors = FloorLibrary.List(_data, _floorsFolder);
        if (shown is { } number)
            Reopen(FloorLibrary.AfterInsert(number, after));
    }

    /// <summary>Removes a floor, then shows again the floor that was on the grid, if it is still there.</summary>
    /// <param name="entry">The floor to remove.</param>
    private void Remove(FloorEntry entry)
    {
        int? shown = _editor?.Number;
        try
        {
            _histories.Clear();
            FloorLibrary.Remove(_data, _floorsFolder, entry.Number);
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _label = $"{_settings.Text.Prompt.Failed} {problem.Message}";
        }

        _floors = FloorLibrary.List(_data, _floorsFolder);
        if (shown is { } number)
            Reopen(_floors.Any(floor => floor.Number == FloorLibrary.AfterRemove(number, entry.Number)) ? FloorLibrary.AfterRemove(number, entry.Number) : null);
    }

    /// <summary>Loads a floor file onto the grid, or shows what is wrong with it.</summary>
    /// <param name="file">The file's path inside AppData.</param>
    private void LoadFile(string file)
    {
        Deselect();
        try
        {
            _editor = _edits.Open(_data, file, _limits);
            _loadedFile = file;
            // A floor shown again may have been saved since, which changes how it reads without being an edit.
            if (_histories.TryGetValue(file, out FloorHistory? history))
                history.Resync(_editor);
            _label = "";
        }
        catch (InvalidDataException problem)
        {
            _editor = null;
            _loadedFile = null;
            _label = problem.Message;
        }
    }

    /// <summary>Asks whether to save the changed floors.</summary>
    private void AskToSave()
    {
        MapEditorPromptText words = _settings.Text.Prompt;
        _prompt = new Prompt(words.SaveAll.Replace("{0}", Numbers(_edits.Changed())),
            [(words.Yes, () => SaveAll()), (words.No, () => { })]);
    }

    /// <summary>Checks every changed floor and writes it back to its file, replacing what is there.</summary>
    /// <returns>Whether they were all saved; the first that fails stops the rest.</returns>
    private bool SaveAll()
    {
        List<string> changed = _edits.Changed();
        string file = "";
        try
        {
            foreach (string next in changed)
            {
                file = next;
                _edits.Save(_data, file);
            }
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _label = $"{_settings.Text.SaveFailed} {Path.GetFileName(file)} {problem.Message}";
            return false;
        }

        // Saving writes wall styles into the floor, which is not an edit to undo.
        if (_editor is not null)
            History?.Resync(_editor);

        string what = changed.Count == 1 ? Path.GetFileName(file) : _settings.Text.Floors.Replace("{0}", changed.Count.ToString());
        string where = _data.IsKeptInSource(file) ? _settings.Text.ToSource : _settings.Text.ToGameOnly;
        _label = $"{_settings.Text.Saved} {what} {where}";
        return true;
    }

    /// <inheritdoc/>
    public void Draw()
    {
        _device.Clear(_settings.BackgroundColor);
        _font.SetTransform(Matrix.Identity);
        _controlFont.SetTransform(Matrix.Identity);
        _rounded.SetTransform(Matrix.Identity);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);
        Rectangle grid = GridArea;
        // Extend the graph paper beyond the grid to back the coordinate labels.
        Rectangle paper = grid;
        paper.Inflate(MapEditorLayout.GridMargin + _settings.GridNumberMargin, MapEditorLayout.GridMargin + _settings.GridNumberMargin);
        _art.Rect(_sprites, paper, _settings.GridColor);
        _sprites.End();

        // Zooming in magnifies lines and doors with the cells, and what is out of view is cut off at the grid's edge.
        _art.SetGridHeight(grid.Height * _view.Total / _view.Cells);
        Rectangle clip = paper;
        if (_view.IsZoomed)
        {
            clip = grid;
            int padding = Math.Max(_art.LineWidth, SelectionGlowWidth);
            clip.Inflate(padding, padding);
        }

        _device.ScissorRectangle = Rectangle.Intersect(_device.Viewport.Bounds, clip);
        _sprites.Begin(samplerState: SamplerState.LinearClamp, rasterizerState: _clipped);
        DrawGrid(grid);
        if (_editor is not null)
            DrawFloor(grid, _editor, _view, DungeonBorderWidth, true);
        if (_selected is { } link && _editor is not null)
        {
            DrawTeleporterLink(grid, _editor, link);
            DrawKeyLink(grid, _editor, link);
        }

        (int Column, int Row)? hovered = Asking ? null : _view.CellAt(grid, _pointer);
        if (_keyFrom is { } keyCell && _editor is not null)
            _rounded.Outline(_sprites, CellArea(grid, _editor, keyCell), 0, 3, _settings.FocusColor);
        if (_pairFrom is { } first && _editor is not null)
            _rounded.Outline(_sprites, CellArea(grid, _editor, first), 0, 3, _settings.FocusColor);
        if (_selected is { } cell && _editor is not null)
            DrawSelectedCell(CellArea(grid, _editor, cell));
        if (_editor is not null && !Asking && !_floorsOpen && !_dropdownOpen)
            DrawToolPreview(grid, _editor);

        _sprites.End();
        _art.SetGridHeight(grid.Height);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);

        // The columns stop at the strip that holds the numbers.
        Rectangle left = MapEditorLayout.LeftColumn(WindowWidth, WindowHeight);
        int stripRight = grid.Right + _settings.GridNumberMargin;
        _art.Rect(_sprites, new Rectangle(0, 0, left.Right + left.X, WindowHeight), _settings.LeftColumnColor);
        _art.Rect(_sprites, new Rectangle(stripRight, 0, WindowWidth - stripRight, WindowHeight), _settings.RightColumnColor);
        DrawColumnLines(grid);
        DrawGridNumbers(grid);
        DrawReadyButton(CloseButton, _settings.Text.Close, true);
        DrawControl(HelpButton, _tutorial.HelpWords, _settings.ControlColor, _settings.ControlHoverColor, _settings.ControlTextColor);
        DrawLabel();
        if (_editor is not null)
            DrawMiniMap(grid, _editor);
        DrawFloors();
        _palette.Draw(_sprites, PaletteNow, _tab, _tool, Brush, Asking ? new Point(-1, -1) : _pointer, _paletteLook,
            History?.CanUndo ?? false, History?.CanRedo ?? false);
        (List<PanelWidget> palette, int paletteRowHeight) = Palette;
        DrawWidgets(palette.Where(widget => widget.Kind == PanelWidgetKind.Icon), paletteRowHeight, palette: true);
        if (_tab == PaletteTab.Objects && !Inspecting)
            DrawComponentsTitle();
        if (Inspecting)
            DrawInspector();
        DrawWidgets(ComponentOptions, ComponentRowHeight, palette: false);
        if (ShowsDoorOptions)
            DrawDoorOptions();
        if (ShowsEntranceOptions)
            DrawEntranceOptions(_editor!);
        if (_floorsOpen)
            DrawFloorList();
        if (_dropdownOpen)
            DrawDropdown();
        if (!_dropdownOpen && !_floorsOpen && !Asking)
            DrawTooltip();
        if (hovered is { } over && !_dropdownOpen && !_floorsOpen)
            DrawCellTooltip(over);
        if (_prompt is not null)
            DrawPrompt();
        if (_insert is not null)
            DrawInsert(_insert);

        _tutorial.Draw(_sprites, _rounded, _font, _art, new Rectangle(0, 0, WindowWidth, WindowHeight), _pointer, TutorialRegion,
            (float)(_time / _settings.GlowSeconds % 1));
        _sprites.End();
    }

    /// <summary>Shows what the tool would touch: the rectangle being dragged out, or, on the walls tab, the side nearest the pointer.</summary>
    /// <param name="grid">The grid's area.</param>
    /// <param name="editor">The floor.</param>
    private void DrawToolPreview(Rectangle grid, FloorEditor editor)
    {
        if (_rectFrom is { } from && _rectTo is { } to)
        {
            Rectangle block = Rectangle.Union(CellArea(grid, editor, from), CellArea(grid, editor, to));
            _art.Rect(_sprites, block, _settings.GlowColor * 0.2f);
            _rounded.Outline(_sprites, block, 0, 3, _settings.GlowColor);
            return;
        }

        if (_tab != PaletteTab.Walls || !ToolActive || _tool == PaintTool.Fill || _view.CellAt(grid, _pointer) is not { } at)
            return;

        (int x, int y) = MapEditorLayout.FloorCell(_gridCells, editor.Width, editor.Height, at.Column, at.Row);
        if (!editor.InFloor(x, y))
            return;

        Rectangle cell = _view.Cell(grid, at.Column, at.Row);
        const int thickness = 6;
        _art.Rect(_sprites, NearestSide(cell, _pointer) switch
        {
            Facing.North => new Rectangle(cell.X, cell.Y - thickness / 2, cell.Width, thickness),
            Facing.South => new Rectangle(cell.X, cell.Bottom - thickness / 2, cell.Width, thickness),
            Facing.West => new Rectangle(cell.X - thickness / 2, cell.Y, thickness, cell.Height),
            _ => new Rectangle(cell.Right - thickness / 2, cell.Y, thickness, cell.Height),
        }, _settings.GlowColor);
    }

    /// <summary>Where a floor's cell is in the window, as the grid is zoomed.</summary>
    /// <param name="grid">The grid's area.</param>
    /// <param name="editor">The floor.</param>
    /// <param name="cell">The floor's cell.</param>
    /// <returns>The area, outside the grid's if the cell is out of view.</returns>
    private Rectangle CellArea(Rectangle grid, FloorEditor editor, (int X, int Y) cell)
    {
        (int column, int row) = MapEditorLayout.GridCell(_gridCells, editor.Width, editor.Height, cell.X, cell.Y);
        return _view.Cell(grid, column, row);
    }

    /// <summary>Draws the one-pixel blue lines between the squares in view.</summary>
    /// <param name="grid">The grid's area.</param>
    private void DrawGrid(Rectangle grid)
    {
        int cells = _view.Cells;
        const int line = 1;
        for (int i = 0; i <= cells; i++)
        {
            int x = i == cells ? grid.Right - line : MapEditorLayout.Cell(grid, cells, i, 0).X;
            int y = i == cells ? grid.Bottom - line : MapEditorLayout.Cell(grid, cells, 0, i).Y;
            _art.Rect(_sprites, new Rectangle(grid.X, y, grid.Width, line), _settings.GridLineColor);
            _art.Rect(_sprites, new Rectangle(x, grid.Y, line, grid.Height), _settings.GridLineColor);
        }
    }

    /// <summary>
    /// Draws the column numbers above and below the grid and the row numbers left and right of it. They are the floor's cell
    /// numbers, counted from 0 at its top left like the cell information's "cell x, y"; a floor smaller than the grid has none
    /// outside it, and with no floor loaded they count the grid's own cells.
    /// </summary>
    /// <param name="grid">The grid's area.</param>
    private void DrawGridNumbers(Rectangle grid)
    {
        int margin = _settings.GridNumberMargin;
        if (margin <= 0)
            return;

        int cells = _view.Cells;
        float size = WindowHeight * _settings.GridNumberTextFraction;
        for (int i = 0; i < cells; i++)
        {
            int across = _view.FirstColumn + i, down = _view.FirstRow + i;
            (int x, int y) = _editor is null ? (across, down) : MapEditorLayout.FloorCell(_gridCells, _editor.Width, _editor.Height, across, down);
            Rectangle column = MapEditorLayout.Cell(grid, cells, i, 0);
            Rectangle row = MapEditorLayout.Cell(grid, cells, 0, i);
            if (_editor is null || (x >= 0 && x < _editor.Width))
                foreach (float cy in new[] { grid.Y - margin / 2f, grid.Bottom + margin / 2f })
                    _font.DrawCentred(_sprites, x.ToString(), new Vector2(column.Center.X, cy), size, _settings.GridNumberColor, column.Width);
            if (_editor is null || (y >= 0 && y < _editor.Height))
                foreach (float cx in new[] { grid.X - margin / 2f, grid.Right + margin / 2f })
                    _font.DrawCentred(_sprites, y.ToString(), new Vector2(cx, row.Center.Y), size, _settings.GridNumberColor, margin);
        }
    }

    /// <summary>
    /// Draws the whole floor small above the "+", box and "-", placed on it as on the grid, and outlines the part the grid shows
    /// while it is zoomed in.
    /// </summary>
    /// <param name="grid">The grid's area, whose height the art goes back to.</param>
    /// <param name="editor">The floor.</param>
    private void DrawMiniMap(Rectangle grid, FloorEditor editor)
    {
        Rectangle map = MapEditorLayout.MiniMap(WindowWidth, WindowHeight, _settings.FloorRowFraction);
        _art.SetGridHeight(map.Height);
        _art.Rect(_sprites, map, _settings.GridColor);
        DrawFloor(map, editor, MapEditorView.Whole(_gridCells), 1);
        _rounded.Outline(_sprites, map, 0, 1, _settings.GridLineColor);
        if (_view.IsZoomed)
            _rounded.Outline(_sprites, _view.AreaIn(map), 0, _settings.MiniMapViewWidth, _settings.MiniMapViewColor);
        _art.SetGridHeight(grid.Height);
    }

    /// <summary>Draws a floor with its lower left cell in the lower left of the grid's cells: the cells, then the walls and doors between them.</summary>
    /// <param name="grid">The area drawn in: the grid's, or the mini-map's.</param>
    /// <param name="editor">The floor.</param>
    /// <param name="view">The part of the grid's cells that the area shows.</param>
    /// <param name="borderWidth">The width of the blue perimeter in pixels.</param>
    /// <param name="showLayer">Whether the layer of the tab shown (the floor's tiles or the ceiling's) is drawn with its pictures.</param>
    private void DrawFloor(Rectangle grid, FloorEditor editor, MapEditorView view, int borderWidth, bool showLayer = false)
    {
        _drawEdgeTextures = showLayer && _tab == PaletteTab.Walls;
        for (int y = 0; y < editor.Height; y++)
        {
            for (int x = 0; x < editor.Width; x++)
            {
                (int column, int row) = MapEditorLayout.GridCell(_gridCells, editor.Width, editor.Height, x, y);
                if (!view.Shows(column, row))
                    continue;

                Rectangle area = view.Cell(grid, column, row);
                Rectangle inner = new(area.X + _art.LineWidth, area.Y + _art.LineWidth, area.Width - _art.LineWidth, area.Height - _art.LineWidth);
                // On the floor tab, open floor shows its picture under its marks; on the ceiling tab, the ceiling's picture lies over the cell.
                if (showLayer && _tab == PaletteTab.Floor && editor.CellAt(x, y) == DungeonCell.Floor && _palette.TextureOf(editor.TileAt(x, y)) is { } floor)
                    _sprites.Draw(floor, inner, Color.White);
                _art.DrawCell(_sprites, area, CellLook.Of(editor, x, y));
                if (showLayer && _tab == PaletteTab.Ceiling && _palette.TextureOf(editor.CeilingTileAt(x, y)) is { } ceiling)
                    _sprites.Draw(ceiling, inner, Color.White * 0.85f);
            }
        }

        // Draw interior edges first so they meet the blue border cleanly.
        for (int y = 0; y < editor.Height; y++)
        {
            for (int x = 0; x < editor.Width; x++)
            {
                Rectangle cell = Cell(x, y);
                if (y > 0)
                    DrawEdge(editor, x, y, Facing.North, cell.Location, true, cell.Width, connected: true);
                if (x > 0)
                    DrawEdge(editor, x, y, Facing.West, cell.Location, false, cell.Height, connected: true);
            }
        }

        for (int x = 0; x < editor.Width; x++)
        {
            DrawBoundary(x, 0, Facing.North);
            DrawBoundary(x, editor.Height - 1, Facing.South);
        }
        for (int y = 0; y < editor.Height; y++)
        {
            DrawBoundary(0, y, Facing.West);
            DrawBoundary(editor.Width - 1, y, Facing.East);
        }

        Rectangle Cell(int x, int y)
        {
            (int column, int row) = MapEditorLayout.GridCell(_gridCells, editor.Width, editor.Height, x, y);
            return view.Cell(grid, column, row);
        }

        void DrawBoundary(int x, int y, Facing side)
        {
            Rectangle cell = Cell(x, y);
            bool horizontal = side is Facing.North or Facing.South;
            bool wall = editor.EdgeAt(x, y, side) == DungeonEdge.Wall;
            int width = wall ? borderWidth : 1;
            var start = new Point(side == Facing.East ? cell.Right - width : cell.X,
                side == Facing.South ? cell.Bottom - width : cell.Y);
            int length = horizontal ? cell.Width : cell.Height;
            if (wall)
            {
                Rectangle line = horizontal
                    ? new Rectangle(start.X, start.Y, length, width)
                    : new Rectangle(start.X, start.Y, width, length);
                _art.Rect(_sprites, line, _settings.GridLineColor);
            }
            else
            {
                DrawEdge(editor, x, y, side, start, horizontal, length);
            }
        }
    }

    /// <summary>Draws a line from the selected cell to the other end of its teleporter, if it is one.</summary>
    /// <param name="grid">The grid's area.</param>
    /// <param name="editor">The floor.</param>
    /// <param name="selected">The selected cell.</param>
    private void DrawTeleporterLink(Rectangle grid, FloorEditor editor, (int X, int Y) selected)
    {
        Vector2 Middle((int X, int Y) cell) => CellArea(grid, editor, cell).Center.ToVector2();

        if (editor.TeleporterPartner(selected.X, selected.Y) is { } partner)
            _art.DrawLink(_sprites, Middle(selected), Middle(partner));
    }

    /// <summary>Finds the side of a cell nearest a point.</summary>
    /// <param name="area">The cell's area.</param>
    /// <param name="point">The point.</param>
    /// <returns>The side.</returns>
    private static Facing NearestSide(Rectangle area, Point point)
    {
        (Facing Side, int Distance)[] sides =
        [
            (Facing.North, point.Y - area.Top), (Facing.South, area.Bottom - point.Y),
            (Facing.West, point.X - area.Left), (Facing.East, area.Right - point.X),
        ];
        return sides.MinBy(side => side.Distance).Side;
    }

    /// <summary>Draws a line from the selected cell to the door its key opens, if it is a key that is linked.</summary>
    /// <param name="grid">The grid's area.</param>
    /// <param name="editor">The floor.</param>
    /// <param name="selected">The selected cell.</param>
    private void DrawKeyLink(Rectangle grid, FloorEditor editor, (int X, int Y) selected)
    {
        if (editor.KeyDoorOf(selected.X, selected.Y) is not { } door)
            return;

        Rectangle doorCell = CellArea(grid, editor, (door.X, door.Y));
        Vector2 end = door.Side == Facing.North
            ? new Vector2(doorCell.Center.X, doorCell.Top)
            : new Vector2(doorCell.Left, doorCell.Center.Y);
        _art.DrawLink(_sprites, CellArea(grid, editor, selected).Center.ToVector2(), end);
    }

    /// <summary>Draws one side of a cell.</summary>
    /// <param name="editor">The floor.</param>
    /// <param name="x">The cell's column.</param>
    /// <param name="y">The cell's row.</param>
    /// <param name="side">The side.</param>
    /// <param name="start">The top left end of the edge's line.</param>
    /// <param name="horizontal">Whether the line runs across the grid.</param>
    /// <param name="length">The line's length.</param>
    /// <param name="connected">Whether there is a square on the other side.</param>
    private void DrawEdge(FloorEditor editor, int x, int y, Facing side, Point start, bool horizontal, int length, bool connected = false)
    {
        _art.DrawEdge(_sprites, start, horizontal, length, editor.EdgeAt(x, y, side), editor.IsHidden(x, y, side), connected);

        // On the walls tab a wall with a picture is drawn with it, as a strip along the edge.
        FloorTile tile = editor.EdgeTileAt(x, y, side);
        if (_drawEdgeTextures && tile.Layer == FloorLayer.Wall && _palette.TextureOf(tile) is { } picture)
        {
            int thickness = Math.Max(3, length / 6);
            _sprites.Draw(picture, horizontal
                ? new Rectangle(start.X, start.Y - thickness / 2, length, thickness)
                : new Rectangle(start.X - thickness / 2, start.Y, thickness, length), Color.White);
        }
    }

    /// <summary>Draws a button of a question box, lighter under the pointer.</summary>
    /// <param name="button">The button's area.</param>
    /// <param name="words">The words on it.</param>
    private void DrawButton(Rectangle button, string words)
    {
        int radius = Math.Max(2, button.Height / 8);
        _rounded.Fill(_sprites, button, radius, button.Contains(_pointer) ? _settings.HoverColor : _settings.ButtonColor);
        _rounded.Outline(_sprites, button, radius, 2, _settings.ButtonBorderColor);
        _font.DrawMiddle(_sprites, words, button.Center.ToVector2(), button.Height * _settings.ButtonTextFraction,
            _settings.TextColor, button.Width - 12);
    }

    /// <summary>Draws the last message, if there is one, in a line above the Close button.</summary>
    private void DrawLabel()
    {
        string label = _pairFrom is not null ? _settings.Text.TeleporterPending : _keyFrom is not null ? _settings.Text.KeyPending : _label;
        if (label.Length == 0)
            return;

        Rectangle column = MapEditorLayout.LeftColumn(WindowWidth, WindowHeight);
        float size = WindowHeight * _settings.LabelTextFraction;
        _font.DrawMiddle(_sprites, label, new Vector2(column.Center.X, MapEditorLayout.ButtonsTop(WindowHeight, _settings.FloorRowFraction) - size * 1.2f), size,
            _settings.LeftColumnTextColor, column.Width);
    }

    /// <summary>Shows the coordinates of the square under the pointer.</summary>
    /// <param name="hovered">The grid cell under the pointer.</param>
    private void DrawCellTooltip((int Column, int Row) hovered)
    {
        if (MapEditorInfo.Coordinates(_editor, _gridCells, hovered.Column, hovered.Row) is not { } coordinates)
            return;

        float size = InfoTextSize;
        float lineHeight = size * _controlFont.LineHeightFraction * 1.15f;
        int pad = Math.Max(3, (int)(size * 0.35f));
        int width = (int)MathF.Ceiling(_controlFont.Width(coordinates, size)) + 2 * pad;
        var box = new Rectangle(0, 0, width, (int)MathF.Ceiling(lineHeight) + 2 * pad);
        // Below and right of the pointer, or the other side of it where the window ends.
        box.X = _pointer.X + 16 + box.Width <= WindowWidth ? _pointer.X + 16 : Math.Max(0, _pointer.X - 8 - box.Width);
        box.Y = Math.Clamp(_pointer.Y + 16, 0, Math.Max(0, WindowHeight - box.Height));
        _rounded.Fill(_sprites, box, 3, _settings.TooltipColor);
        _rounded.Outline(_sprites, box, 3, 1, _settings.ButtonBorderColor);
        _controlFont.DrawLeft(_sprites, coordinates, new Vector2(box.X + pad, box.Y + pad), size, _settings.TooltipTextColor, box.Width);
    }

    /// <summary>Draws the lines that part the grid and its numbers from the columns either side.</summary>
    /// <param name="grid">The grid's area.</param>
    private void DrawColumnLines(Rectangle grid)
    {
        int width = _settings.ColumnLineWidth;
        _art.Rect(_sprites, new Rectangle(grid.X - _settings.GridNumberMargin - width, 0, width, WindowHeight), _settings.ColumnLineColor);
        _art.Rect(_sprites, new Rectangle(grid.Right + _settings.GridNumberMargin, 0, width, WindowHeight), _settings.ColumnLineColor);
    }

    /// <summary>Draws the component palette or the active component's options.</summary>
    private void DrawWidgets(IEnumerable<PanelWidget> widgets, int rowHeight, bool palette)
    {
        float size = rowHeight * _settings.PanelTextFraction;
        var glowing = new List<Rectangle>();
        foreach (PanelWidget widget in widgets)
        {
            float textTop = widget.Area.Center.Y - size * _font.LineHeightFraction / 2;
            switch (widget.Kind)
            {
                case PanelWidgetKind.Icon:
                    Rectangle swatch = widget.Area;
                    _art.Rect(_sprites, swatch, _settings.GridColor);
                    if (widget.Icon!.Tile != EditorTile.Empty)
                        _art.DrawSwatchTile(_sprites, swatch, widget.Icon.Tile);
                    else
                        _art.DrawSwatchEdge(_sprites, swatch, widget.Icon.Edge, widget.Icon.Hidden);

                    if (widget.Option.Length > 0 || widget.Compass.Length > 0)
                    {
                        bool set = palette ? _component?.Icon?.Key == widget.Icon.Key
                            : ShowsAsSet(widget.Option) || (widget.Option == FloorOptions.Teleporter && _pairFrom is not null)
                                || (widget.Option == FloorOptions.Key && _keyFrom is not null);
                        if (set)
                            glowing.Add(swatch);
                        else if (!Asking && swatch.Contains(_pointer))
                            _rounded.Outline(_sprites, swatch, 0, _settings.IconBorderWidth + 2, _settings.HoverColor);
                    }

                    // The border goes last, so it stays on the edge over the hover outline, which shows just inside it.
                    _rounded.Outline(_sprites, swatch, 0, _settings.IconBorderWidth, _settings.IconOutlineColor);

                    break;
                case PanelWidgetKind.Check:
                    var box = new Rectangle(widget.Area.X, widget.Area.Y + 3, rowHeight - 6, rowHeight - 6);
                    if (ShowsAsSet(widget.Option))
                    {
                        _rounded.Fill(_sprites, box, 0, _settings.CheckColor);
                        glowing.Add(box);
                    }
                    _rounded.Outline(_sprites, box, 0, 1, _settings.ButtonBorderColor);
                    _font.DrawLeft(_sprites, widget.Label, new Vector2(box.Right + 7, textTop), size, _settings.LeftColumnTextColor,
                        widget.Area.Right - box.Right - 7);
                    break;
                case PanelWidgetKind.Choice:
                    string? mob = ShownMob();
                    var choice = new Rectangle(widget.Area.X + 1, widget.Area.Y + 2, widget.Area.Width - 2, widget.Area.Height - 4);
                    _rounded.Fill(_sprites, choice, 0, _dropdownOpen ? _settings.FocusColor : _settings.TextBoxColor);
                    _rounded.Outline(_sprites, choice, 0, 1, _settings.ButtonBorderColor);
                    _font.DrawLeft(_sprites, MobLabel(mob ?? FloorOptions.RandomMob), new Vector2(choice.X + 3, textTop), size,
                        _settings.TextColor, choice.Width - 6 - size);
                    _font.DrawMiddle(_sprites, "v", new Vector2(choice.Right - size * 0.7f, choice.Center.Y), size, _settings.DimTextColor);
                    if (mob is not null)
                        glowing.Add(choice);

                    break;
                default:
                    bool enabled = _editor is not null && _selected is { } cell && _editor.IsOn(widget.Option, cell.X, cell.Y);
                    bool focused = enabled && _focus == widget.Option;
                    var field = new Rectangle(widget.Area.X + 1, widget.Area.Y + 2, widget.Area.Width - 2, widget.Area.Height - 4);
                    _rounded.Fill(_sprites, field, 0, focused ? _settings.FocusColor : _settings.TextBoxColor);
                    _rounded.Outline(_sprites, field, 0, 1, enabled ? _settings.ButtonBorderColor : _settings.GridLineColor);
                    string text = focused ? _buffer + "_" : enabled ? _editor!.TextOf(widget.Option, _selected!.Value.X, _selected.Value.Y) : "";
                    _font.DrawLeft(_sprites, text, new Vector2(field.X + 3, textTop), size, _settings.TextColor, field.Width - 6);
                    if (focused)
                        glowing.Add(field);
                    break;
            }
        }

        // Last, so that no neighbour covers a glow's halo.
        glowing.ForEach(DrawGlow);
    }

    /// <summary>Draws the selection fill, border and rotating glow around a map cell.</summary>
    private void DrawSelectedCell(Rectangle area)
    {
        _art.Rect(_sprites, area, Color.Red * 0.10f);
        _rounded.Outline(_sprites, area, 0, 1, Color.Red);
        area.Inflate(SelectionGlowWidth, SelectionGlowWidth);
        GlowOutline.Draw(area, (float)(_time / _settings.GlowSeconds % 1), Color.Red, SelectionGlowWidth,
            (piece, color) => _art.Rect(_sprites, piece, color), halo: false);
    }

    /// <summary>Draws the light that circles a selected option.</summary>
    /// <param name="area">The square.</param>
    private void DrawGlow(Rectangle area) => GlowOutline.Draw(area, (float)(_time / _settings.GlowSeconds % 1), _settings.GlowColor,
        _settings.GlowWidth, (piece, color) => _art.Rect(_sprites, piece, color));

    /// <summary>Draws the tooltip of the icon under the pointer, to the left of the pointer so it stays over the grid, not off the window.</summary>
    private void DrawTooltip()
    {
        string? key = Palette.Widgets.Concat(ComponentOptions)
            .FirstOrDefault(widget => widget.Icon is not null && widget.Area.Contains(_pointer))?.Icon!.Key
            ?? (ShowsDoorOptions ? DoorOptions.Styles.Where(item => item.Area.Contains(_pointer))
                .Select(item => DoorStyleTooltip(item.Style)).FirstOrDefault() : null);
        if (key is null || !_settings.Text.Tooltips.TryGetValue(key, out string? words))
            return;

        float size = InfoTextSize;
        int pad = Math.Max(3, (int)(size * 0.35f));
        var box = new Rectangle(0, 0, (int)MathF.Ceiling(_controlFont.Width(words, size)) + 2 * pad, (int)(size * _controlFont.LineHeightFraction) + 2 * pad);
        box.X = Math.Clamp(_pointer.X + 16, 0, Math.Max(0, WindowWidth - box.Width));
        box.Y = Math.Clamp(_pointer.Y - box.Height / 2, 0, Math.Max(0, WindowHeight - box.Height));
        _rounded.Fill(_sprites, box, 3, _settings.TooltipColor);
        _rounded.Outline(_sprites, box, 3, 1, _settings.ButtonBorderColor);
        _controlFont.DrawLeft(_sprites, words, new Vector2(box.X + pad, box.Y + pad), size, _settings.TooltipTextColor, box.Width);
    }

    /// <summary>Draws the list of mobs under a combat's box, the one picked marked and the row under the pointer lighter.</summary>
    private void DrawDropdown()
    {
        if (DropdownLayout() is not { } layout)
            return;

        _rounded.Fill(_sprites, layout.Panel, 0, _settings.PanelColor);
        string? picked = ShownMob();
        for (int i = 0; i < layout.Rows.Length; i++)
        {
            Rectangle row = layout.Rows[i];
            string id = i == 0 ? FloorOptions.RandomMob : _mobs[i - 1].Id;
            if (id == picked)
                _rounded.Fill(_sprites, row, 0, _settings.ButtonColor);
            else if (row.Contains(_pointer))
                _rounded.Fill(_sprites, row, 0, _settings.HoverColor);

            float size = row.Height * _settings.PanelTextFraction;
            _font.DrawLeft(_sprites, MobLabel(id), new Vector2(row.X + 4, row.Center.Y - size * _font.LineHeightFraction / 2), size,
                _settings.TextColor, row.Width - 8);
        }

        _rounded.Outline(_sprites, layout.Panel, 0, 1, _settings.ButtonBorderColor);
    }

    /// <summary>Draws the floor bar: "+", the box showing the chosen floor, "-" and Save.</summary>
    private void DrawFloors()
    {
        if (_floors.Count == 0)
        {
            Rectangle column = MapEditorLayout.LeftColumn(WindowWidth, WindowHeight);
            _font.DrawMiddle(_sprites, _settings.Text.NoFloorFiles, new Vector2(column.Center.X, WindowHeight * 0.05f),
                WindowHeight * _settings.LabelTextFraction, _settings.LeftColumnTextColor, column.Width);
            return;
        }

        (Rectangle plus, Rectangle box, Rectangle minus, Rectangle save) = FloorBar;
        DrawFloorStep(plus, _settings.Text.Insert, ChosenFloor is not null && FloorLibrary.HasRoom(_floors, _limits.MaxFloorNumber));
        DrawFloorStep(minus, _settings.Text.Remove, CanRemoveFloor);
        DrawReadyButton(save, _settings.Text.Save, _canSave);

        DrawFloorTabs();
        float size = ControlTextSize(box);
        _rounded.Fill(_sprites, box, 3, _floorsOpen ? _settings.ControlSelectedColor
            : !Asking && box.Contains(_pointer) ? _settings.ControlHoverColor : _settings.ControlColor);
        string chosen = _floors.FirstOrDefault(floor => floor.File == _loadedFile) is { } shown ? FloorName(shown) : "";
        _controlFont.DrawMiddle(_sprites, chosen, box.Center.ToVector2(), size, _settings.ControlTextColor, box.Width - 6);
    }

    /// <summary>Draws the floor tabs: the floor on the grid lit, and "*" after a floor with unsaved changes.</summary>
    private void DrawFloorTabs()
    {
        FloorTabsLayout strip = FloorTabs;
        float size = ControlTextSize(FloorBar.Box);
        for (int i = 0; i < strip.Tabs.Length; i++)
        {
            Rectangle tab = strip.Tabs[i];
            FloorEntry entry = _floors[strip.First + i];
            Color fill = entry.File == _loadedFile ? _settings.ControlSelectedColor
                : !Asking && tab.Contains(_pointer) ? _settings.ControlHoverColor : _settings.ControlColor;
            _rounded.Fill(_sprites, tab, 3, fill);
            string number = entry.Number > 0 ? entry.Number.ToString() : (strip.First + i + 1).ToString();
            _controlFont.DrawMiddle(_sprites, number + (_edits.IsChanged(entry.File) ? "*" : ""), tab.Center.ToVector2(), size,
                _settings.ControlTextColor, tab.Width - 4);
        }

        if (strip.Previous != Rectangle.Empty)
        {
            DrawFloorStep(strip.Previous, "<", LoadedFloorIndex > 0);
            DrawFloorStep(strip.Next, ">", LoadedFloorIndex < _floors.Count - 1);
        }
    }

    /// <summary>Draws the open list of floors over the left column.</summary>
    private void DrawFloorList()
    {
        float size = ControlTextSize(FloorBar.Box);
        FloorListLayout list = FloorList;
        _rounded.Fill(_sprites, list.Area, 0, _settings.ControlColor);
        if (list.LastFirstLine > 0)
        {
            _rounded.Fill(_sprites, list.Track, list.Track.Width / 2, _settings.ControlHoverColor);
            _rounded.Fill(_sprites, list.Thumb, list.Thumb.Width / 2, _settings.ControlScrollColor);
        }

        for (int i = 0; i < list.Rows.Length; i++)
        {
            Rectangle row = list.Rows[i];
            FloorEntry entry = _floors[list.FirstFloor + i];
            if (entry.File == _loadedFile)
                _rounded.Fill(_sprites, row, 0, _settings.ControlSelectedColor);
            else if (!Asking && row.Contains(_pointer))
                _rounded.Fill(_sprites, row, 0, _settings.ControlHoverColor);

            _controlFont.DrawMiddle(_sprites, FloorName(entry), row.Center.ToVector2(), size, _settings.ControlTextColor, row.Width - 6);
        }

        _rounded.Outline(_sprites, list.Area, 0, 1, _settings.ControlSelectedColor);
    }

    /// <summary>The words for a floor: "Floor #", or the file's name when the file could not be read.</summary>
    /// <param name="entry">The floor.</param>
    /// <returns>The words.</returns>
    private string FloorTitle(FloorEntry entry) =>
        entry.Number > 0 ? _settings.Text.Floor.Replace("{0}", entry.Number.ToString()) : entry.Name;

    /// <summary>A floor's words in the box and the list: its title, with "*" after it while it has unsaved changes.</summary>
    /// <param name="entry">The floor.</param>
    /// <returns>The words.</returns>
    private string FloorName(FloorEntry entry) => FloorTitle(entry) + (_edits.IsChanged(entry.File) ? " *" : "");

    /// <summary>Draws the "+" or "-" button of the floor bar: a bold symbol that lights up under the pointer while the button works.</summary>
    /// <param name="button">The button's area.</param>
    /// <param name="symbol">The symbol.</param>
    /// <param name="enabled">Whether the button works.</param>
    private void DrawFloorStep(Rectangle button, string symbol, bool enabled)
    {
        FillControl(button, _settings.ControlColor, enabled ? _settings.ControlHoverColor : _settings.ControlColor);
        _font.DrawMiddle(_sprites, symbol, button.Center.ToVector2(), button.Height * _settings.StepSymbolFraction,
            _settings.ControlTextColor, button.Width);
    }

    /// <summary>Draws the Save or Close button: light green when it works, greyed out when it does not.</summary>
    /// <param name="button">The button's area.</param>
    /// <param name="words">The words on it.</param>
    /// <param name="enabled">Whether the button works.</param>
    private void DrawReadyButton(Rectangle button, string words, bool enabled)
    {
        if (enabled)
            DrawControl(button, words, _settings.ReadyColor, _settings.ReadyHoverColor, _settings.ReadyTextColor);
        else
            DrawControl(button, words, _settings.DisabledColor, _settings.DisabledColor, _settings.DisabledTextColor);
    }

    /// <summary>Draws a small control with its words in the middle.</summary>
    /// <param name="button">The control's area.</param>
    /// <param name="words">The words.</param>
    /// <param name="fill">The background.</param>
    /// <param name="hover">The background under the pointer.</param>
    /// <param name="text">The words' colour.</param>
    private void DrawControl(Rectangle button, string words, Color fill, Color hover, Color text)
    {
        FillControl(button, fill, hover);
        _controlFont.DrawMiddle(_sprites, words, button.Center.ToVector2(), ControlTextSize(button), text, button.Width - 6);
    }

    /// <summary>Fills a small control, in its hover colour under the pointer unless a question or the floor list is open.</summary>
    /// <param name="button">The control's area.</param>
    /// <param name="fill">The background.</param>
    /// <param name="hover">The background under the pointer.</param>
    private void FillControl(Rectangle button, Color fill, Color hover) =>
        _rounded.Fill(_sprites, button, 3, !Asking && !_floorsOpen && button.Contains(_pointer) ? hover : fill);

    /// <summary>The size of a control's words.</summary>
    /// <param name="control">The control's area.</param>
    /// <returns>The text size.</returns>
    private float ControlTextSize(Rectangle control) => control.Height * _settings.ControlTextFraction;

    /// <summary>Finds the tooltip key for a door style.</summary>
    /// <param name="style">The style under the pointer.</param>
    /// <returns>The key in the editor's tooltip settings.</returns>
    private static string DoorStyleTooltip(DungeonDoorStyle style) => style switch
    {
        DungeonDoorStyle.Oak => "doorStyleOak",
        DungeonDoorStyle.Steel => "doorStyleSteel",
        _ => "doorStyle1",
    };

    /// <summary>Draws the right column's heading and the line under it.</summary>
    private void DrawComponentsTitle()
    {
        (Rectangle title, Rectangle rule, _) = RightColumn;
        string heading = _component?.Icon is { } icon && _settings.Text.Tooltips.TryGetValue(icon.Key, out string? name)
            ? name : _settings.Text.Components;
        _font.DrawLeft(_sprites, heading, title.Location.ToVector2(), title.Height / _font.LineHeightFraction,
            _settings.LeftColumnTextColor, title.Width);
        _art.Rect(_sprites, rule, _settings.IconOutlineColor);
    }

    /// <summary>Draws the entrance's tick boxes and their words in the right column.</summary>
    /// <param name="editor">The floor.</param>
    private void DrawEntranceOptions(FloorEditor editor)
    {
        Rectangle[] boxes = EntranceBoxes;
        Rectangle body = RightColumn.Body;
        for (int i = 0; i < boxes.Length; i++)
        {
            Rectangle box = boxes[i];
            bool enabled = editor.IsOn((EntranceSetting)i);
            if (enabled)
                _rounded.Fill(_sprites, box, 0, _settings.CheckColor);
            _rounded.Outline(_sprites, box, 0, 1, _settings.ButtonBorderColor);
            float size = box.Height * 0.85f;
            _controlFont.DrawLeft(_sprites, _settings.Text.EntranceOptions[i],
                new Vector2(box.Right + 8, box.Center.Y - size * _controlFont.LineHeightFraction / 2), size,
                _settings.LeftColumnTextColor, body.Right - box.Right - 8);
            if (enabled)
                DrawGlow(box);
        }
    }

    /// <summary>Draws the sides and style choices for visible two-way doors in the right column.</summary>
    private void DrawDoorOptions()
    {
        DoorOptionsLayout layout = DoorOptions;
        if (_editor is not { } editor || _selected is not { } cell)
            return;

        foreach (DoorStyleOptions row in layout.Styles)
        {
            Rectangle area = row.Area;
            _art.Rect(_sprites, area, _settings.GridColor);
            Texture2D sprite = row.Style switch
            {
                DungeonDoorStyle.Oak => _oakDoor,
                DungeonDoorStyle.Steel => _steelDoor,
                _ => _steelDoor,
            };
            Rectangle picture = area;
            picture.Inflate(-(_settings.IconBorderWidth + 3), -(_settings.IconBorderWidth + 3));
            _sprites.Draw(sprite, picture, Color.White);
            _rounded.Outline(_sprites, area, 0, _settings.IconBorderWidth, _settings.IconOutlineColor);

            bool stylePlaced = false;
            for (int i = 0; i < row.Boxes.Length; i++)
            {
                var side = (Facing)i;
                bool placed = editor.EdgeAt(cell.X, cell.Y, side) == DungeonEdge.Door
                    && !editor.IsHidden(cell.X, cell.Y, side) && editor.DoorStyleAt(cell.X, cell.Y, side) == row.Style;
                stylePlaced |= placed;
                Rectangle box = row.Boxes[i];
                if (placed)
                    _rounded.Fill(_sprites, box, 0, _settings.CheckColor);
                _rounded.Outline(_sprites, box, 0, 1, _settings.ButtonBorderColor);
                _font.DrawMiddle(_sprites, _settings.Text.Sides[i], box.Center.ToVector2(), box.Height * 0.6f,
                    _settings.LeftColumnTextColor, box.Width);
                if (placed)
                    DrawGlow(box);
            }

            if (stylePlaced)
                DrawGlow(area);
        }

        if (DoorFace is not { } face)
            return;

        DoorDetails details = editor.DetailsAt(face);
        float size = InfoTextSize;
        _font.DrawLeft(_sprites, $"Door face · {_settings.Text.Sides[(int)face.Side]}",
            new Vector2(layout.LeftTorch.X, layout.LeftTorch.Y - 24), size, _settings.LeftColumnTextColor, layout.Area.Width);
        DrawTorchCheck(layout.LeftTorch, "Left torch", details.LeftTorch);
        DrawTorchCheck(layout.RightTorch, "Right torch", details.RightTorch);
        DrawTorchCheck(layout.Inward, "Opens inward", details.Opens == DoorDetails.Inward);
        DrawTorchCheck(layout.Outward, "Opens outward", details.Opens == DoorDetails.Outward);
        DrawField(layout.Writing, "Door writing", details.Text, DoorWritingField);
        DrawField(layout.Ink, "Writing color", details.Ink, DoorInkField);

        void DrawTorchCheck(Rectangle area, string text, bool on)
        {
            var box = new Rectangle(area.X, area.Y, area.Height, area.Height);
            if (on)
                _rounded.Fill(_sprites, box, 0, _settings.CheckColor);
            _rounded.Outline(_sprites, box, 0, 1, _settings.ButtonBorderColor);
            _font.DrawLeft(_sprites, text, new Vector2(box.Right + 8, box.Y + 3), size,
                _settings.LeftColumnTextColor, area.Width - box.Width - 8);
            if (on)
                DrawGlow(box);
        }

        void DrawField(Rectangle area, string label, string value, string field)
        {
            bool focused = _focus == field;
            _font.DrawLeft(_sprites, label, new Vector2(area.X, area.Y - 20), size,
                _settings.LeftColumnTextColor, area.Width);
            _rounded.Fill(_sprites, area, 0, focused ? _settings.FocusColor : _settings.TextBoxColor);
            _rounded.Outline(_sprites, area, 0, 1, _settings.ButtonBorderColor);
            _font.DrawLeft(_sprites, focused ? _buffer + "_" : value, new Vector2(area.X + 6, area.Y + 5), size,
                _settings.TextColor, area.Width - 12);
            if (focused)
                DrawGlow(area);
        }
    }

    /// <summary>Draws the box that inserts a floor over everything.</summary>
    /// <param name="question">What it shows as chosen.</param>
    private void DrawInsert(InsertQuestion question)
    {
        InsertPopupLayout layout = InsertLayout;
        MapEditorPromptText words = _settings.Text.Prompt;
        _rounded.Fill(_sprites, layout.Panel, 8, _settings.PanelColor);
        _rounded.Outline(_sprites, layout.Panel, 8, 2, _settings.ButtonBorderColor);
        float size = layout.Above.Height * 0.62f;
        _font.DrawMiddle(_sprites, words.Insert, layout.Title.Center.ToVector2(), layout.Title.Height * 0.6f, _settings.TextColor, layout.Title.Width);
        string floor = FloorTitle(question.Floor);
        DrawChoiceOfPlace(layout.Above, words.Above.Replace("{0}", floor), question.IsAbove, size);
        DrawChoiceOfPlace(layout.Below, words.Below.Replace("{0}", floor), !question.IsAbove, size);
        _font.DrawMiddle(_sprites, words.Size, layout.SizeTitle.Center.ToVector2(), size, _settings.TextColor, layout.SizeTitle.Width);

        _font.DrawMiddle(_sprites, question.Width.ToString(), layout.WidthValue.Center.ToVector2(), layout.WidthValue.Height * 0.7f,
            _settings.TextColor, layout.WidthValue.Width);
        _font.DrawMiddle(_sprites, words.Times, layout.Times.Center.ToVector2(), size, _settings.TextColor, layout.Times.Width);
        _font.DrawMiddle(_sprites, question.Height.ToString(), layout.HeightValue.Center.ToVector2(), layout.HeightValue.Height * 0.7f,
            _settings.TextColor, layout.HeightValue.Width);
        DrawSpinner(layout.WidthUp, true);
        DrawSpinner(layout.WidthDown, false);
        DrawSpinner(layout.HeightUp, true);
        DrawSpinner(layout.HeightDown, false);

        _art.Rect(_sprites, layout.Line, _settings.ButtonBorderColor);
        DrawButton(layout.Add, words.AddFloor);
        DrawButton(layout.Cancel, words.Cancel);
    }

    /// <summary>Draws a tick box of the insert box with its words.</summary>
    /// <param name="row">The line, with the box at its left.</param>
    /// <param name="words">The words.</param>
    /// <param name="ticked">Whether the box is ticked.</param>
    /// <param name="size">The words' size.</param>
    private void DrawChoiceOfPlace(Rectangle row, string words, bool ticked, float size)
    {
        var box = new Rectangle(row.X, row.Y + row.Height / 6, row.Height * 2 / 3, row.Height * 2 / 3);
        _rounded.Fill(_sprites, box, 0, ticked ? _settings.CheckColor : _settings.TextBoxColor);
        _rounded.Outline(_sprites, box, 0, 1, _settings.ButtonBorderColor);
        _font.DrawLeft(_sprites, words, new Vector2(box.Right + 10, row.Center.Y - size * _font.LineHeightFraction / 2), size,
            _settings.TextColor, row.Right - box.Right - 10);
    }

    /// <summary>Draws a triangle button of the insert box.</summary>
    /// <param name="button">The button's area.</param>
    /// <param name="up">Whether it points up.</param>
    private void DrawSpinner(Rectangle button, bool up)
    {
        _rounded.Fill(_sprites, button, 4, button.Contains(_pointer) ? _settings.HoverColor : _settings.ButtonColor);
        float tip = up ? button.Y + button.Height * 0.25f : button.Bottom - button.Height * 0.25f;
        float foot = up ? button.Bottom - button.Height * 0.25f : button.Y + button.Height * 0.25f;
        float half = button.Height * 0.32f;
        _art.Triangle(_sprites, new Vector2(button.Center.X, tip), new Vector2(button.Center.X - half, foot),
            new Vector2(button.Center.X + half, foot), _settings.TextColor);
    }

    /// <summary>Draws the question over everything: its words, and a button for each answer.</summary>
    private void DrawPrompt()
    {
        if (_prompt is null)
            return;

        (Rectangle panel, Rectangle message, Rectangle[] buttons) = PromptLayout;
        _rounded.Fill(_sprites, panel, 8, _settings.PanelColor);
        _rounded.Outline(_sprites, panel, 8, 2, _settings.ButtonBorderColor);
        _font.DrawMiddle(_sprites, _prompt.Message, message.Center.ToVector2(), message.Height * 0.4f, _settings.TextColor, message.Width);
        for (int i = 0; i < buttons.Length; i++)
            DrawButton(buttons[i], _prompt.Buttons[i].Label);
    }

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

/// <summary>A question being asked: its words and what each answer does.</summary>
/// <param name="Message">The question.</param>
/// <param name="Buttons">The answers, each with the words on its button.</param>
internal sealed record Prompt(string Message, (string Label, Action Answer)[] Buttons);

/// <summary>The box that inserts a floor, as it is filled in.</summary>
/// <param name="Floor">The floor the new one goes above or below.</param>
/// <param name="IsAbove">Whether it goes above.</param>
/// <param name="Width">The new floor's number of cells across.</param>
/// <param name="Height">Its number of cells down.</param>
internal sealed record InsertQuestion(FloorEntry Floor, bool IsAbove, int Width, int Height);

/// <summary>Where the parts of the box that inserts a floor are.</summary>
/// <param name="Panel">The box.</param>
/// <param name="Title">Its title.</param>
/// <param name="Above">The line with the "above" tick box.</param>
/// <param name="Below">The line with the "below" tick box.</param>
/// <param name="SizeTitle">The size's heading.</param>
/// <param name="WidthUp">The triangle that widens the floor.</param>
/// <param name="WidthValue">The width.</param>
/// <param name="WidthDown">The triangle that narrows it.</param>
/// <param name="Times">The sign between the width and the height.</param>
/// <param name="HeightUp">The triangle that heightens the floor.</param>
/// <param name="HeightValue">The height.</param>
/// <param name="HeightDown">The triangle that shortens it.</param>
/// <param name="Line">The line above the buttons.</param>
/// <param name="Add">The button that inserts the floor.</param>
/// <param name="Cancel">The button that closes the box.</param>
internal sealed record InsertPopupLayout(
    Rectangle Panel, Rectangle Title, Rectangle Above, Rectangle Below, Rectangle SizeTitle, Rectangle WidthUp, Rectangle WidthValue,
    Rectangle WidthDown, Rectangle Times, Rectangle HeightUp, Rectangle HeightValue, Rectangle HeightDown, Rectangle Line,
    Rectangle Add, Rectangle Cancel);

/// <summary>A door icon and its own north, east, south, and west controls.</summary>
internal sealed record DoorStyleOptions(DungeonDoorStyle Style, Rectangle Area, Rectangle[] Boxes);

/// <summary>The door styles and the controls for the active door face.</summary>
internal sealed record DoorOptionsLayout(Rectangle Area, DoorStyleOptions[] Styles, Rectangle LeftTorch,
    Rectangle RightTorch, Rectangle Inward, Rectangle Outward, Rectangle Writing, Rectangle Ink);

/// <summary>The picture beside an option's tick boxes: a swatch of a tile or an edge.</summary>
/// <param name="Key">Its name in <c>tooltips</c> in the editor's settings, where its tooltip is.</param>
/// <param name="Tile">The tile it shows, or <see cref="EditorTile.Empty"/> if it shows an edge.</param>
/// <param name="Edge">The edge it shows, if it shows one.</param>
/// <param name="Hidden">Whether the edge is a hidden door.</param>
internal sealed record PanelIcon(string Key, EditorTile Tile, DungeonEdge Edge = DungeonEdge.Open, bool Hidden = false);

/// <summary>Formats the coordinates shown when the pointer is over a map square.</summary>
internal static class MapEditorInfo
{
    /// <summary>Returns grid coordinates for an empty editor, or floor coordinates for a square on the loaded floor.</summary>
    internal static string? Coordinates(FloorEditor? editor, int cells, int column, int row)
    {
        if (editor is null)
            return $"{column}, {row}";

        (int x, int y) = MapEditorLayout.FloorCell(cells, editor.Width, editor.Height, column, row);
        return editor.InFloor(x, y) ? $"{x}, {y}" : null;
    }
}

/// <summary>What a widget in the options for a cell is.</summary>
internal enum PanelWidgetKind
{
    /// <summary>A swatch of what the options after it set; when it has an option of its own, clicking it turns the option on or off.</summary>
    Icon,
    /// <summary>A tick box with its words.</summary>
    Check,
    /// <summary>A box to type in.</summary>
    Text,
    /// <summary>A box that opens a list to pick one from.</summary>
    Choice,
}

/// <summary>One widget in the options for a cell.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Option">The option it belongs to; see <see cref="FloorOptions"/>. Empty for an icon that is not itself an option.</param>
/// <param name="Label">Its words; empty when the icon says it.</param>
/// <param name="Area">Where it is, in the window.</param>
/// <param name="Icon">The swatch an icon widget shows; null for the others.</param>
internal sealed record PanelWidget(PanelWidgetKind Kind, string Option, string Label, Rectangle Area, PanelIcon? Icon = null)
{
    /// <summary>For the icon in the middle of a compass, the kind its tick boxes set; empty for every other widget.</summary>
    public string Compass { get; init; } = "";
}

/// <summary>Layout arithmetic for the Dungeon Crawler Map Editor that needs nothing but numbers.</summary>
internal static class MapEditorLayout
{
    /// <summary>The square grid: as tall as the window less a <see cref="GridMargin"/> border, centred across it (or as wide as a window that is narrower than tall).</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="numberMargin">The width of the strip kept free on each side for the column and row numbers; the columns beside the grid end at its outer edge.</param>
    /// <returns>The grid's area in the window.</returns>
    public static Rectangle Grid(int width, int height, int numberMargin = 0)
    {
        int side = Math.Max(1, Math.Min(width, height) - 2 * (GridMargin + numberMargin));
        return new Rectangle((width - side) / 2, (height - side) / 2, side, side);
    }

    /// <summary>The space left of the grid, with a small gap from the window's edge and the grid, where the buttons and floor list go.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <returns>The area, as tall as the window.</returns>
    public static Rectangle LeftColumn(int width, int height)
    {
        int gap = Math.Max(4, height / 60);
        return new Rectangle(gap, 0, Math.Max(1, Grid(width, height).X - 2 * gap), height);
    }

    /// <summary>The mini-map: a square at the top of the space left of the grid, as wide as the floor bar's "+", box and "-".</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="rowFraction">A control's height as a part of the window's height.</param>
    /// <returns>The mini-map's area.</returns>
    public static Rectangle MiniMap(int width, int height, float rowFraction)
    {
        int side = 2 * RowHeight(height, rowFraction) + FloorBoxWidth(width, height, rowFraction) + 2 * BarGap;
        return new Rectangle(LeftColumn(width, height).X, (int)(height * 0.02f), side, side);
    }

    /// <summary>The space in pixels between the floor bar's controls.</summary>
    private const int BarGap = 3;

    // The floor box and Save share equally what the square "+" and "-" leave of the column.
    private static int FloorBoxWidth(int width, int height, float rowFraction) =>
        Math.Max(1, (LeftColumn(width, height).Width - 2 * RowHeight(height, rowFraction) - 3 * BarGap) / 2);

    /// <summary>The Close button: at the bottom of the space left of the grid, at its right, the size of the Save button.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="rowFraction">A control's height as a part of the window's height.</param>
    /// <returns>The button's area.</returns>
    public static Rectangle CloseButton(int width, int height, float rowFraction)
    {
        Rectangle save = FloorBar(width, height, rowFraction).Save;
        return new Rectangle(save.X, ButtonsTop(height, rowFraction), save.Width, save.Height);
    }

    /// <summary>The top of the Close button.</summary>
    /// <param name="height">The window's height.</param>
    /// <param name="rowFraction">A control's height as a part of the window's height.</param>
    /// <returns>The button's top.</returns>
    public static int ButtonsTop(int height, float rowFraction) => height - (int)(height * 0.02f) - RowHeight(height, rowFraction);

    private static int RowHeight(int height, float rowFraction) => Math.Max(1, (int)(height * rowFraction));

    /// <summary>The off-white border round the grid, in pixels.</summary>
    public const int GridMargin = 6;

    /// <summary>
    /// The floor bar under the mini-map: a "+" button, the box that opens the list of floors, a "-" button and the Save button.
    /// </summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="rowFraction">The bar's height as a part of the window's height.</param>
    /// <returns>The four areas, the box and Save sharing equally what the square buttons leave.</returns>
    public static (Rectangle Plus, Rectangle Box, Rectangle Minus, Rectangle Save) FloorBar(int width, int height, float rowFraction)
    {
        Rectangle column = LeftColumn(width, height);
        int rowHeight = RowHeight(height, rowFraction);
        int top = MiniMap(width, height, rowFraction).Bottom + 2 * BarGap;
        int wide = FloorBoxWidth(width, height, rowFraction);
        var plus = new Rectangle(column.X, top, rowHeight, rowHeight);
        var box = new Rectangle(plus.Right + BarGap, top, wide, rowHeight);
        var minus = new Rectangle(box.Right + BarGap, top, rowHeight, rowHeight);
        return (plus, box, minus, new Rectangle(column.Right - wide, top, wide, rowHeight));
    }

    /// <summary>
    /// The list of floors under the floor bar, one floor to a line, down to above the Close button. When the floors do not all
    /// fit, it scrolls a floor at a time and has a scroll bar at its right.
    /// </summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="floors">The number of floors.</param>
    /// <param name="firstLine">The floor asked to be at the top; kept within what the list can scroll to.</param>
    /// <param name="rowFraction">A line's height as a part of the window's height.</param>
    /// <param name="scrollBarFraction">The scroll bar's width as a part of the window's height.</param>
    /// <returns>The places of the floors in view, and the scroll bar.</returns>
    public static FloorListLayout FloorList(int width, int height, int floors, int firstLine, float rowFraction, float scrollBarFraction)
    {
        Rectangle column = LeftColumn(width, height);
        int rowHeight = RowHeight(height, rowFraction);
        int top = FloorBar(width, height, rowFraction).Box.Bottom + 2;
        int bottom = ButtonsTop(height, rowFraction) - (int)(height * 0.08f);
        int linesThatFit = Math.Max(0, Math.Min(floors, (bottom - top) / rowHeight));
        int lastFirstLine = linesThatFit == 0 ? 0 : Math.Max(0, floors - linesThatFit);
        int first = Math.Clamp(firstLine, 0, lastFirstLine);
        var area = new Rectangle(column.X, top, column.Width, linesThatFit * rowHeight);

        int barWidth = lastFirstLine > 0 ? Math.Max(4, (int)(height * scrollBarFraction)) : 0;
        Rectangle track = Rectangle.Empty;
        Rectangle thumb = Rectangle.Empty;
        if (barWidth > 0)
        {
            track = new Rectangle(area.Right - barWidth, top, barWidth, area.Height);
            int thumbHeight = Math.Max(barWidth, track.Height * linesThatFit / floors);
            thumb = new Rectangle(track.X, track.Y + (track.Height - thumbHeight) * first / lastFirstLine, barWidth, thumbHeight);
        }

        int rowWidth = Math.Max(1, area.Width - barWidth);
        Rectangle[] rows = [.. Enumerable.Range(0, linesThatFit).Select(i => new Rectangle(area.X, top + i * rowHeight, rowWidth, rowHeight))];
        return new FloorListLayout(area, rows, first, lastFirstLine, linesThatFit, track, thumb);
    }

    /// <summary>The question box: a panel in the middle of the window with the question above a row of answer buttons.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="widthFraction">The panel's width as a part of the window's width.</param>
    /// <param name="buttons">The number of answers.</param>
    /// <returns>The panel, the area for the question and the area of each answer.</returns>
    public static (Rectangle Panel, Rectangle Message, Rectangle[] Buttons) Prompt(int width, int height, float widthFraction, int buttons)
    {
        int panelWidth = Math.Max(1, (int)(width * widthFraction));
        int panelHeight = Math.Max(1, (int)(height * 0.24f));
        var panel = new Rectangle((width - panelWidth) / 2, (height - panelHeight) / 2, panelWidth, panelHeight);
        int pad = Math.Max(4, height / 60);
        int buttonHeight = (int)(panelHeight * 0.3f);
        var message = new Rectangle(panel.X + pad, panel.Y + pad, Math.Max(1, panel.Width - 2 * pad), Math.Max(1, panelHeight - buttonHeight - 3 * pad));
        int count = Math.Max(1, buttons);
        int buttonWidth = Math.Max(1, (panel.Width - pad * (count + 1)) / count);
        Rectangle[] answers = [.. Enumerable.Range(0, buttons).Select(i =>
            new Rectangle(panel.X + pad + i * (buttonWidth + pad), panel.Bottom - pad - buttonHeight, buttonWidth, buttonHeight))];
        return (panel, message, answers);
    }

    /// <summary>
    /// The strip of floor tabs under the floor bar: a numbered tab for each floor in a line. When they do not all fit, the strip
    /// shows the ones round the floor on the grid, with a step button at each end for the floor before and after it.
    /// </summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="rowFraction">A control's height as a part of the window's height.</param>
    /// <param name="floors">The number of floors.</param>
    /// <param name="loaded">The place in the list of the floor on the grid.</param>
    /// <returns>The places of the tabs in view and of the step buttons.</returns>
    public static FloorTabsLayout FloorTabs(int width, int height, float rowFraction, int floors, int loaded)
    {
        Rectangle column = LeftColumn(width, height);
        int rowHeight = RowHeight(height, rowFraction);
        int top = FloorBar(width, height, rowFraction).Plus.Bottom + BarGap;
        int tabWidth = rowHeight * 5 / 4;
        int pitch = tabWidth + BarGap;
        bool all = floors * pitch - BarGap <= column.Width;
        int room = all ? column.Width : column.Width - 2 * (rowHeight + BarGap);
        int fit = Math.Max(1, Math.Min(floors, (room + BarGap) / pitch));
        int first = all ? 0 : Math.Clamp(loaded - fit / 2, 0, floors - fit);
        int left = column.X + (all ? 0 : rowHeight + BarGap);
        Rectangle[] tabs = [.. Enumerable.Range(0, fit).Select(i => new Rectangle(left + i * pitch, top, tabWidth, rowHeight))];
        Rectangle before = all ? Rectangle.Empty : new Rectangle(column.X, top, rowHeight, rowHeight);
        Rectangle after = all ? Rectangle.Empty : new Rectangle(column.Right - rowHeight, top, rowHeight, rowHeight);
        return new FloorTabsLayout(tabs, first, before, after);
    }

    /// <summary>The space for the options: the left column between the floor bar and the Close button.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="rowFraction">A control's height as a part of the window's height.</param>
    /// <returns>The area.</returns>
    public static Rectangle OptionsArea(int width, int height, float rowFraction)
    {
        Rectangle column = LeftColumn(width, height);
        int top = FloorBar(width, height, rowFraction).Plus.Bottom + 2 * BarGap + RowHeight(height, rowFraction) + 8;
        return new Rectangle(column.X, top, column.Width, Math.Max(1, ButtonsTop(height, rowFraction) - 4 - top));
    }

    /// <summary>Lays out the existing options for the selected component in the right column.</summary>
    internal static List<PanelWidget> ComponentOptions(PanelWidget component, Rectangle body, int rowHeight, string[] sides)
    {
        if (component.Compass == FloorOptions.VisibleDoor)
            return []; // The visible door has a dedicated panel for its sides and styles.
        if (component.Compass.Length > 0)
            return [.. Enum.GetValues<Facing>().Select(side => new PanelWidget(PanelWidgetKind.Check,
                FloorOptions.ForSide(component.Compass, side), sides[(int)side],
                new Rectangle(body.X, body.Y + (int)side * (rowHeight + 5), body.Width, rowHeight)))];

        int swatch = Math.Min(body.Width, rowHeight);
        var placement = component with { Area = new Rectangle(body.X, body.Y, swatch, swatch) };
        var options = new List<PanelWidget> { placement };
        if (component.Option == FloorOptions.Combat || FloorOptions.WithText.Contains(component.Option))
        {
            PanelWidgetKind kind = component.Option == FloorOptions.Combat ? PanelWidgetKind.Choice : PanelWidgetKind.Text;
            options.Add(new PanelWidget(kind, component.Option, "", new Rectangle(body.X, body.Y + rowHeight + 8, body.Width, rowHeight)));
        }
        return options;
    }

    /// <summary>The kinds of the compass blocks: the four kinds of door and the light source.</summary>
    public static readonly string[] CompassKinds =
        [FloorOptions.VisibleDoor, FloorOptions.HiddenDoor, FloorOptions.VisibleOneWay, FloorOptions.HiddenOneWay, FloorOptions.LightSource];

    /// <summary>
    /// The box that inserts a floor, in the middle of the window: the title, the two places, the size's heading, a triangle
    /// above and below each of the width and height, a line, and two buttons.
    /// </summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <returns>Where each part is.</returns>
    public static InsertPopupLayout InsertPopup(int width, int height)
    {
        int unit = Math.Max(4, height / 23);
        var panel = new Rectangle((width - 11 * unit) / 2, (height - 12 * unit) / 2, 11 * unit, 12 * unit);
        Rectangle At(float x, float y, float wide, float high) => new(
            panel.X + (int)(x * unit), panel.Y + (int)(y * unit), (int)(wide * unit), (int)(high * unit));

        return new InsertPopupLayout(panel,
            Title: At(0.5f, 0.4f, 10, 1.2f),
            Above: At(2, 2, 8, 0.9f),
            Below: At(2, 3.1f, 8, 0.9f),
            SizeTitle: At(0.5f, 4.4f, 10, 0.9f),
            WidthUp: At(2, 5.5f, 2.5f, 0.9f),
            WidthValue: At(2, 6.5f, 2.5f, 1.2f),
            WidthDown: At(2, 7.8f, 2.5f, 0.9f),
            Times: At(4.75f, 6.5f, 1.5f, 1.2f),
            HeightUp: At(6.5f, 5.5f, 2.5f, 0.9f),
            HeightValue: At(6.5f, 6.5f, 2.5f, 1.2f),
            HeightDown: At(6.5f, 7.8f, 2.5f, 0.9f),
            Line: At(0.8f, 9.3f, 9.4f, 0) with { Height = 2 },
            Add: At(0.8f, 10, 4.5f, 1.3f),
            Cancel: At(5.7f, 10, 4.5f, 1.3f));
    }

    /// <summary>The right column: its heading, the line under it and the space below.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <param name="left">Where the right column starts.</param>
    /// <param name="titleFraction">The height of the heading as a part of the window's height.</param>
    /// <returns>Where each part is.</returns>
    public static (Rectangle Title, Rectangle Rule, Rectangle Body) RightColumn(int width, int height, int left, float titleFraction)
    {
        int gap = Math.Max(4, height / 60);
        int x = left + gap, wide = Math.Max(1, width - x - gap);
        var title = new Rectangle(x, (int)(height * 0.02f), wide, (int)(height * titleFraction));
        var rule = new Rectangle(x, title.Bottom + gap / 3, wide, 2);
        int top = rule.Bottom + gap;
        return (title, rule, new Rectangle(x, top, wide, Math.Max(1, height - top - gap)));
    }

    /// <summary>The entrance's four tick boxes, one under another.</summary>
    /// <param name="body">The space under the right column's heading.</param>
    /// <param name="boxSide">The side of a tick box.</param>
    /// <returns>The boxes, in the order of <see cref="EntranceSetting"/>.</returns>
    public static Rectangle[] EntranceBoxes(Rectangle body, int boxSide) =>
        [.. Enum.GetValues<EntranceSetting>().Select((_, i) => new Rectangle(body.X, body.Y + i * (boxSide * 3 / 2), boxSide, boxSide))];

    /// <summary>Where a click ticks an entrance box: the box and its words, to the column's edge.</summary>
    /// <param name="box">The tick box.</param>
    /// <param name="right">The right edge of the column.</param>
    /// <returns>The area.</returns>
    public static Rectangle EntranceRow(Rectangle box, int right) => new(box.X, box.Y - box.Height / 4, right - box.X, box.Height * 3 / 2);

    /// <summary>Lays out a compass for each style and the active door face's detail fields.</summary>
    public static DoorOptionsLayout DoorOptions(Rectangle body, int iconSide, int boxSide, int boxGap)
    {
        int gap = Math.Max(6, boxGap);
        boxSide = Math.Min(boxSide, Math.Max(1, (body.Width - 5 * gap) / 5));
        int step = boxSide + gap;
        int rowHeight = 3 * boxSide + 2 * gap;
        int icon = Math.Clamp(iconSide, boxSide, Math.Max(boxSide, Math.Min(rowHeight, body.Width - 3 * step)));
        DungeonDoorStyle[] styles = [.. Enum.GetValues<DungeonDoorStyle>().Where(style => style != DungeonDoorStyle.Arched)];
        var rows = new DoorStyleOptions[styles.Length];
        for (int index = 0; index < styles.Length; index++)
        {
            int y = body.Y + index * (rowHeight + gap);
            int start = body.X + icon + gap;
            Rectangle Box(int x, int r) => new(start + x * step, y + r * step, boxSide, boxSide);
            rows[index] = new DoorStyleOptions(styles[index],
                new Rectangle(body.X, y + (rowHeight - icon) / 2, icon, icon),
                [Box(1, 0), Box(2, 1), Box(1, 2), Box(0, 1)]);
        }
        int details = body.Y + styles.Length * (rowHeight + gap) + 28;
        var leftTorch = new Rectangle(body.X, details, body.Width, 22);
        var rightTorch = new Rectangle(body.X, leftTorch.Bottom + gap, body.Width, 22);
        var inward = new Rectangle(body.X, rightTorch.Bottom + gap, body.Width, 22);
        var outward = new Rectangle(body.X, inward.Bottom + gap, body.Width, 22);
        var writing = new Rectangle(body.X, outward.Bottom + 26, body.Width, 25);
        var ink = new Rectangle(body.X, writing.Bottom + 26, body.Width, 25);
        return new DoorOptionsLayout(new Rectangle(body.X, body.Y, body.Width, ink.Bottom - body.Y), rows, leftTorch, rightTorch, inward, outward, writing, ink);
    }

    /// <summary>The compass blocks: the four kinds of door and the light source.</summary>
    private const int CompassBlocks = 5;

    /// <summary>The space in pixels above and below an icon in a line, and between the widgets of a line and between compass blocks.</summary>
    private const int Pad = 3, Between = 6;

    /// <summary>
    /// Lays out the options for a cell. Every icon is <paramref name="iconSide"/> pixels square (the size of a grid cell). The four kinds
    /// of door and the light source are a compass: the icon in the middle, with the tick boxes of north above it, south below it, west
    /// left of it and east right of it, each <paramref name="boxGap"/> pixels from the icon and centred on it, and
    /// <paramref name="compassPerRow"/> of them side by side. The stairs up stand right of the hidden two-way door and the stairs
    /// down right of the hidden one-way door, level with its icon. The other lines are one icon, or several, then any tick box, text
    /// box or list, which takes the width that is left. The stairs, entrance, exit, darkness, magic seal, inaccessible, pit, chute, rotators, key, chest,
    /// combat and teleporter have no tick box: their icon is clicked. An icon's area and a tick box's area are exactly what is drawn.
    /// In an area too short for them, the lines are packed with no space between them.
    /// </summary>
    /// <param name="area">The area for the options.</param>
    /// <param name="compassPerRow">How many compass blocks stand side by side.</param>
    /// <param name="iconSide">The side of an icon.</param>
    /// <param name="boxSide">The side of a tick box.</param>
    /// <param name="boxGap">The distance from a compass icon to its tick boxes.</param>
    /// <param name="visibleDoorSide">The side of the visible two-way door's icon, which has no tick boxes.</param>
    /// <param name="pad">The space in pixels above and below an icon in a line.</param>
    /// <returns>The widgets, and the height of a plain line.</returns>
    public static (List<PanelWidget> Widgets, int RowHeight) PanelWidgets(Rectangle area, int compassPerRow, int iconSide, int boxSide, int boxGap,
        int visibleDoorSide, int pad = Pad)
    {
        var widgets = new List<PanelWidget>();
        int rowHeight = iconSide + 2 * pad;
        int y = area.Y;

        void Row(params (PanelWidgetKind Kind, string Option, float Weight, PanelIcon? Icon)[] parts)
        {
            int fixedWidth = parts.Sum(part => part.Kind switch { PanelWidgetKind.Icon => iconSide, PanelWidgetKind.Check => boxSide, _ => 0 }) + (parts.Length - 1) * Between;
            float flexible = parts.Where(part => part.Kind is PanelWidgetKind.Text or PanelWidgetKind.Choice).Sum(part => part.Weight);
            float spare = Math.Max(1, area.Width - fixedWidth);
            int x = area.X;
            foreach ((PanelWidgetKind kind, string option, float weight, PanelIcon? icon) in parts)
            {
                switch (kind)
                {
                    case PanelWidgetKind.Icon:
                        widgets.Add(new PanelWidget(kind, option, "", new Rectangle(x, y + pad, iconSide, iconSide), icon));
                        x += iconSide + Between;
                        break;
                    case PanelWidgetKind.Check:
                        widgets.Add(new PanelWidget(kind, option, "", new Rectangle(x, y + (rowHeight - boxSide) / 2, boxSide, boxSide)));
                        x += boxSide + Between;
                        break;
                    default:
                        int width = (int)(spare * weight / flexible);
                        widgets.Add(new PanelWidget(kind, option, "", new Rectangle(x, y, width, rowHeight)));
                        x += width + Between;
                        break;
                }
            }

            y += rowHeight;
        }

        (PanelWidgetKind, string, float, PanelIcon?) Icon(PanelIcon icon, string option = "") => (PanelWidgetKind.Icon, option, 0, icon);
        (PanelWidgetKind, string, float, PanelIcon?) Check(string option) => (PanelWidgetKind.Check, option, 0, null);
        (PanelWidgetKind, string, float, PanelIcon?) Box(PanelWidgetKind kind, string option, float weight = 1) => (kind, option, weight, null);

        var pending = new List<(PanelIcon Icon, string Kind, PanelIcon? Extra, string ExtraOption)>();

        // Compass blocks wait until a row of them is full, then are laid out side by side and centred.
        void Sides(PanelIcon icon, string kind, PanelIcon? extra = null, string extraOption = "")
        {
            pending.Add((icon, kind, extra, extraOption));
            if (pending.Count == compassPerRow)
                FlushCompass();
        }

        void FlushCompass()
        {
            if (pending.Count == 0)
                return;

            int blockSide = iconSide + 2 * (boxGap + boxSide);
            int total = pending.Sum(block => blockSide + (block.Extra is null ? 0 : Between + iconSide)) + (pending.Count - 1) * Between;
            int x = area.X + Math.Max(0, (area.Width - total) / 2);
            foreach ((PanelIcon icon, string kind, PanelIcon? extra, string extraOption) in pending)
            {
                int iconX = x + boxSide + boxGap, iconY = y + boxSide + boxGap;
                int boxX = iconX + (iconSide - boxSide) / 2, boxY = iconY + (iconSide - boxSide) / 2;
                Rectangle Box(int left, int top) => new(left, top, boxSide, boxSide);
                if (kind == FloorOptions.VisibleDoor)
                {
                    // Its sides are ticked in the right column, so it is a bigger icon in the block's place.
                    var door = new Rectangle(x + (blockSide - visibleDoorSide) / 2, y + (blockSide - visibleDoorSide) / 2, visibleDoorSide, visibleDoorSide);
                    widgets.Add(new PanelWidget(PanelWidgetKind.Icon, "", "", door, icon) { Compass = kind });
                    x += blockSide + Between;
                    continue;
                }

                widgets.Add(new PanelWidget(PanelWidgetKind.Check, FloorOptions.ForSide(kind, Facing.North), "", Box(boxX, y)));
                widgets.Add(new PanelWidget(PanelWidgetKind.Check, FloorOptions.ForSide(kind, Facing.West), "", Box(x, boxY)));
                widgets.Add(new PanelWidget(PanelWidgetKind.Icon, "", "", new Rectangle(iconX, iconY, iconSide, iconSide), icon) { Compass = kind });
                widgets.Add(new PanelWidget(PanelWidgetKind.Check, FloorOptions.ForSide(kind, Facing.East), "", Box(iconX + iconSide + boxGap, boxY)));
                widgets.Add(new PanelWidget(PanelWidgetKind.Check, FloorOptions.ForSide(kind, Facing.South), "", Box(boxX, iconY + iconSide + boxGap)));
                x += blockSide;
                if (extra is not null)
                {
                    widgets.Add(new PanelWidget(PanelWidgetKind.Icon, extraOption, "", new Rectangle(x + Between, iconY, iconSide, iconSide), extra));
                    x += Between + iconSide;
                }

                x += Between;
            }

            pending.Clear();
            y += blockSide + pad;
        }

        PanelIcon Tile(string key, EditorTile tile) => new(key, tile);

        Sides(new PanelIcon("visibleDoor", EditorTile.Empty, DungeonEdge.Door), FloorOptions.VisibleDoor);
        Sides(new PanelIcon("hiddenDoor", EditorTile.Empty, DungeonEdge.Door, true), FloorOptions.HiddenDoor,
            new PanelIcon("stairsUp", EditorTile.StairsUp), FloorOptions.StairsUp);
        Sides(new PanelIcon("visibleOneWay", EditorTile.Empty, DungeonEdge.OneWayNorth), FloorOptions.VisibleOneWay);
        Sides(new PanelIcon("hiddenOneWay", EditorTile.Empty, DungeonEdge.OneWayNorth, true), FloorOptions.HiddenOneWay,
            new PanelIcon("stairsDown", EditorTile.StairsDown), FloorOptions.StairsDown);
        FlushCompass();
        Sides(Tile("lightSource", EditorTile.LightSource), FloorOptions.LightSource);
        FlushCompass();
        Row(Icon(Tile("entrance", EditorTile.Entrance), FloorOptions.Entrance), Icon(Tile("exit", EditorTile.Exit), FloorOptions.Exit));
        Row(Icon(Tile("darkness", EditorTile.Darkness), FloorOptions.Darkness));
        Row(Icon(Tile("magicSeal", EditorTile.MagicSeal), FloorOptions.MagicSeal));
        Row(Icon(Tile("inaccessible", EditorTile.Inaccessible), FloorOptions.Inaccessible));
        Row(Icon(Tile("pit", EditorTile.Pit), FloorOptions.Pit), Icon(Tile("chute", EditorTile.Chute), FloorOptions.Chute),
            Icon(Tile("rotatorClockwise", EditorTile.RotatorClockwise), FloorOptions.RotatorClockwise),
            Icon(Tile("rotatorCounterClockwise", EditorTile.RotatorCounterClockwise), FloorOptions.RotatorCounterClockwise));
        Row(Icon(Tile("messageSign", EditorTile.Message), FloorOptions.Message), Icon(Tile("messagePost", EditorTile.MessagePost), FloorOptions.Message), Check(FloorOptions.Message), Box(PanelWidgetKind.Text, FloorOptions.Message));
        Row(Icon(Tile("comment", EditorTile.Comment), FloorOptions.Comment), Check(FloorOptions.Comment), Box(PanelWidgetKind.Text, FloorOptions.Comment));
        Row(Icon(Tile("key", EditorTile.Key), FloorOptions.Key), Icon(Tile("chest", EditorTile.Chest), FloorOptions.Chest));
        Row(Icon(Tile("combat", EditorTile.Combat), FloorOptions.Combat), Box(PanelWidgetKind.Choice, FloorOptions.Combat));
        Row(Icon(Tile("specialEvent", EditorTile.SpecialEvent), FloorOptions.SpecialEvent), Check(FloorOptions.SpecialEvent));
        Row(Icon(Tile("teleporter", EditorTile.Teleporter), FloorOptions.Teleporter));
        return pad > 0 && widgets.Max(widget => widget.Area.Bottom) > area.Bottom
            ? PanelWidgets(area, compassPerRow, iconSide, boxSide, boxGap, visibleDoorSide, 0)
            : (widgets, rowHeight);
    }

    /// <summary>The area of a grid cell. Cell edges are rounded from the grid's own size, so the cells fill it exactly.</summary>
    /// <param name="grid">The grid's area.</param>
    /// <param name="cells">The number of cells across and down.</param>
    /// <param name="column">The column, from 0 at the left.</param>
    /// <param name="row">The row, from 0 at the top.</param>
    /// <returns>The cell's area.</returns>
    public static Rectangle Cell(Rectangle grid, int cells, int column, int row)
    {
        int left = grid.X + Edge(column, grid.Width, cells);
        int right = grid.X + Edge(column + 1, grid.Width, cells);
        int top = grid.Y + Edge(row, grid.Height, cells);
        int bottom = grid.Y + Edge(row + 1, grid.Height, cells);
        return new Rectangle(left, top, right - left, bottom - top);
    }

    // Where the line before cell number "index" lies, in pixels from the grid's edge. Cell and CellAt both go by this, so a click lands in the cell it is drawn in.
    private static int Edge(int index, int length, int cells) => (int)MathF.Round(index * (float)length / cells);

    // The cell along one axis that holds an offset in pixels from the grid's edge, found against the same edges the cells are drawn from.
    internal static int CellAlong(int offset, int length, int cells)
    {
        int index = Math.Clamp(offset * cells / length, 0, cells - 1);
        while (index > 0 && offset < Edge(index, length, cells))
            index--;

        while (index < cells - 1 && offset >= Edge(index + 1, length, cells))
            index++;

        return index;
    }

    /// <summary>Finds the grid cell under a point: the cell that <see cref="Cell"/> draws there, to the pixel.</summary>
    /// <param name="grid">The grid's area.</param>
    /// <param name="cells">The number of cells across and down.</param>
    /// <param name="point">The point in the window.</param>
    /// <returns>The cell's column and row, or <see langword="null"/> if the point is outside the grid.</returns>
    public static (int Column, int Row)? CellAt(Rectangle grid, int cells, Point point) =>
        grid.Contains(point) ? (CellAlong(point.X - grid.X, grid.Width, cells), CellAlong(point.Y - grid.Y, grid.Height, cells)) : null;

    /// <summary>Finds the grid cell for a floor's cell, with the floor in the middle of the grid (a floor of an odd size is half a cell nearer the top left).</summary>
    /// <param name="cells">The number of cells across and down the grid.</param>
    /// <param name="floorWidth">The floor's width in cells.</param>
    /// <param name="floorHeight">The floor's height in cells.</param>
    /// <param name="x">The floor cell's column, from 0 at the left.</param>
    /// <param name="y">The floor cell's row, from 0 at the top.</param>
    /// <returns>The grid column and row (negative or past the grid if the floor is bigger than the grid).</returns>
    public static (int Column, int Row) GridCell(int cells, int floorWidth, int floorHeight, int x, int y) =>
        (x + (cells - floorWidth) / 2, y + (cells - floorHeight) / 2);

    /// <summary>Finds the floor's cell under a grid cell, the other way round from <see cref="GridCell"/>.</summary>
    /// <param name="cells">The number of cells across and down the grid.</param>
    /// <param name="floorWidth">The floor's width in cells.</param>
    /// <param name="floorHeight">The floor's height in cells.</param>
    /// <param name="column">The grid column.</param>
    /// <param name="row">The grid row from the top.</param>
    /// <returns>The floor cell's column and row; they are outside the floor if the grid cell is.</returns>
    public static (int X, int Y) FloorCell(int cells, int floorWidth, int floorHeight, int column, int row) =>
        (column - (cells - floorWidth) / 2, row - (cells - floorHeight) / 2);
}

/// <summary>Where the floor tabs and their step buttons are.</summary>
/// <param name="Tabs">A place for each tab in view; the first is for floor <see cref="First"/> of the list.</param>
/// <param name="First">The place in the list of the first floor in view.</param>
/// <param name="Previous">The button for the floor before the one on the grid, or an empty area when every floor has a tab.</param>
/// <param name="Next">The button for the floor after it, or an empty area when every floor has a tab.</param>
internal readonly record struct FloorTabsLayout(Rectangle[] Tabs, int First, Rectangle Previous, Rectangle Next);

/// <summary>Where the list of floors and its scroll bar are.</summary>
/// <param name="Area">The space the list takes, scroll bar included; the mouse wheel scrolls the list when over it.</param>
/// <param name="Rows">A place for each floor in view; the first is for floor <see cref="FirstFloor"/> of the list.</param>
/// <param name="FirstLine">The floor at the top.</param>
/// <param name="LastFirstLine">The furthest floor that can be at the top; 0 when every floor fits.</param>
/// <param name="LinesInView">How many floors fit.</param>
/// <param name="Track">The scroll bar, or an empty area when every floor fits.</param>
/// <param name="Thumb">The part of the scroll bar showing which floors are in view.</param>
internal readonly record struct FloorListLayout(
    Rectangle Area, Rectangle[] Rows, int FirstLine, int LastFirstLine, int LinesInView, Rectangle Track, Rectangle Thumb)
{
    /// <summary>The place in the list of the first floor in view.</summary>
    public int FirstFloor => FirstLine;

    /// <summary>Whether a floor is in view.</summary>
    /// <param name="floor">The floor's place in the list.</param>
    /// <returns><see langword="true"/> if it has a place on screen.</returns>
    public bool Shows(int floor) => floor >= FirstFloor && floor < FirstFloor + Rows.Length;

    /// <summary>The first floor to have at the top so a floor is in view, moving the list no further than it must.</summary>
    /// <param name="floor">The floor's place in the list.</param>
    /// <returns>The place of the floor at the top.</returns>
    public int FirstLineShowing(int floor) =>
        Math.Clamp(Math.Max(Math.Min(FirstLine, floor), floor - LinesInView + 1), 0, LastFirstLine);

    /// <summary>The line at the top when the middle of the thumb is at a height on the scroll bar.</summary>
    /// <param name="y">The height in the window.</param>
    /// <returns>The line.</returns>
    public int LineAt(int y)
    {
        int travel = Track.Height - Thumb.Height;
        return travel <= 0 ? 0 : Math.Clamp((int)MathF.Round((y - Track.Y - Thumb.Height / 2f) * LastFirstLine / travel), 0, LastFirstLine);
    }
}
