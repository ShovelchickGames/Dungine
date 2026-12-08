// 261208_code
// 261208_documentation

using Dungine.Data;
using Dungine.Rules;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace Dungine.Scenes;

/// <summary>
/// The Dungeon Crawler Map Editor, shown in Design Mode where the town's well would start the dungeon crawler: a square grid as
/// tall as the window and centred across it. To its left, every floor in the floors folder is listed in two columns as
/// "Level #", read when the editor opens (the first is shown at once), each with a "+" to the left of its name that
/// inserts a blank floor below it and a "-" to the right that removes it (each asks first); clicking a name shows that
/// floor in the middle of the grid; a floor keeps its unsaved changes (marked "*") while another is shown.
/// The mouse wheel over the grid zooms in and out.
/// Under the list a Save button asks, then writes every changed floor back to the file it came from, beside a Close button. To the right, the cell under
/// the pointer is described, and clicking a cell selects it and lists below that the options for what the cell is
/// (doors on its sides, stairs, pit, teleporter and so on), each a swatch of its icon followed by its tick boxes and text boxes. Everything it shows is set in
/// AppData/DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json.
/// </summary>
internal sealed class MapEditorScene : IScene
{
    private const string SettingsFile = "DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json";

    // A held Backspace deletes once, waits this long, then deletes this often.
    private const double BackspaceDelay = 0.4;
    private const double BackspaceRepeat = 0.04;
    private const int MaxTextLength = 120;

    private readonly GraphicsDevice _device;
    private readonly GameData _data;
    private readonly MapEditorSettings _settings;
    // The grid is as many cells across and down as the largest floor can be.
    private readonly int _gridCells;
    private readonly SpriteBatch _sprites;
    private readonly RoundedShapes _rounded;
    private readonly UiFont _font;
    private readonly UiFont _controlFont;
    private readonly MapEditorArt _art;
    private List<FloorEntry> _floors = [];
    private Prompt? _prompt;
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
        _gridCells = DungeonLimits.Load(data).MaxFloorSize;
        _view = MapEditorView.Whole(_gridCells);
        _label = "";
        _sprites = new SpriteBatch(device);
        _rounded = new RoundedShapes(device);
        _font = new UiFont(device, data, _settings.Font);
        _controlFont = new UiFont(device, data, _settings.ControlFont);
        _art = new MapEditorArt(device, _font, _settings.Art);
        data.KeepInSource(_settings.FloorsFolder);
        _floors = FloorLibrary.List(data, _settings.FloorsFolder);
        _mobs = MobChoices.List(data, _settings.MobsFolder);
        if (_floors.FirstOrDefault(floor => floor.Number > 0) is { } first)
            LoadFile(first.File);
        // Without a source tree, as in a copy of the published game, say at once that saves go no further than this game.
        if (_label.Length == 0 && !data.IsKeptInSource(_settings.FloorsFolder))
            _label = _settings.Text.NoSource;
    }

    /// <summary>The question Esc and the window's Close button ask here, a name in Game/Dialog.json.</summary>
    public string Question => _settings.Question;

    /// <inheritdoc/>
    public bool ResizableWindow => true;

    /// <inheritdoc/>
    public Point? OwnWindowSize => new Point(_settings.WindowWidth, _settings.WindowHeight);

    /// <inheritdoc/>
    public bool ClosesOnQuit => _prompt is not null || _dropdownOpen || _floorsOpen || _focus is not null || _pairFrom is not null || _keyFrom is not null || _selected is not null || _edits.Changed().Count > 0;

    private int WindowWidth => _device.Viewport.Width;

    private int WindowHeight => _device.Viewport.Height;

    private Rectangle GridArea => MapEditorLayout.Grid(WindowWidth, WindowHeight, _settings.GridNumberMargin);

    /// <summary>The Close button, at the bottom of the left column.</summary>
    private Rectangle CloseButton => MapEditorLayout.CloseButton(WindowWidth, WindowHeight, _settings.FloorRowFraction);

    /// <summary>The "+" button, the box that opens the list of floors, the "-" button and the Save button, under the mini-map.</summary>
    private (Rectangle Plus, Rectangle Box, Rectangle Minus, Rectangle Save) FloorBar =>
        MapEditorLayout.FloorBar(WindowWidth, WindowHeight, _settings.FloorRowFraction);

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

    /// <summary>The widgets of the options for the selected cell, and the height of one line of them.</summary>
    private (List<PanelWidget> Widgets, int RowHeight) Options => MapEditorLayout.PanelWidgets(
        MapEditorLayout.OptionsArea(WindowWidth, WindowHeight), _settings.CompassPerRow, MapEditorLayout.Cell(GridArea, _gridCells, 0, 0).Width,
        _settings.CompassBoxSide, _settings.CompassBoxGap);

    /// <inheritdoc/>
    public IScene Update(TimeSpan elapsed, SceneInput input)
    {
        IScene stay = UpdateHere(elapsed, input);
        return _closing ? _close() : stay;
    }

    private IScene UpdateHere(TimeSpan elapsed, SceneInput input)
    {
        _pointer = input.Pointer;
        KeyboardState keyboard = Keyboard.GetState();
        // A floor changes only by a click or by typing, so only then is it worth comparing the floors with their files.
        bool mayChange = input.Clicked || _focus is not null;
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

            if (input.QuitPressed)
            {
                if (_dropdownOpen)
                    _dropdownOpen = false;
                else if (_floorsOpen)
                    _floorsOpen = false;
                else if (_focus is not null)
                    _focus = null;
                else if (_pairFrom is not null)
                    _pairFrom = null;
                else if (_keyFrom is not null)
                    _keyFrom = null;
                else if (_selected is not null)
                    _selected = null;
                else
                    GuardUnsaved(() => _closing = true);
        _pairFrom = null;
        _keyFrom = null;

                return this;
            }

            if (_focus is not null)
                Type(elapsed, input, keyboard);
            ScrollFloors(input);
            ZoomGrid(input);
            if (input.Clicked)
                Click();
        }
        finally
        {
            _keyboardBefore = keyboard;
            if (mayChange)
                _canSave = _edits.Changed().Count > 0;
        }

        return this;
    }

    /// <summary>Acts on a click outside the file chooser: a button, an option of the selected cell, or a grid cell.</summary>
    private void Click()
    {
        if (_dropdownOpen)
        {
            ClickDropdown();
            return;
        }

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
        else if (CloseButton.Contains(_pointer))
        {
            _focus = null;
            GuardUnsaved(() => _closing = true);
        }
        else if (ClickFloorBar())
        {
            _focus = null;
        }
        else if (_selected is not null && ClickOption())
        {
            return;
        }
        else if (_view.CellAt(GridArea, _pointer) is { } at)
        {
            _focus = null;
            if (_editor is { } editor)
            {
                (int x, int y) = MapEditorLayout.FloorCell(_gridCells, editor.Width, editor.Height, at.Column, at.Row);
                if (_pairFrom is { } first)
                {
                    // The second square: the two become a teleporter. Clicking the first square again, or a square that cannot be one, cancels.
                    _pairFrom = null;
                    if ((x, y) != first && editor.InFloor(x, y) && !editor.Pair(first.X, first.Y, x, y))
                        _label = _settings.Text.Refused;
                    _selected = editor.InFloor(x, y) ? (x, y) : first;
                    return;
                }

                if (_keyFrom is { } key)
                {
                    // The door: the side of the clicked square nearest the pointer, if that side is a door.
                    Rectangle area = _view.Cell(GridArea, at.Column, at.Row);
                    Facing side = NearestSide(area, _pointer);
                    if (editor.LinkKey(key.X, key.Y, x, y, side))
                    {
                        _keyFrom = null;
                        _selected = key;
                    }
                    else
                        _label = _settings.Text.NotADoor;
                    return;
                }

                _selected = editor.InFloor(x, y) ? (x, y) : null;
            }
            else
            {
                _selected = null;
        _pairFrom = null;
        _keyFrom = null;
            }
        }
        else
        {
            _focus = null;
        }
    }

    /// <summary>Acts on a click on one of the selected cell's options.</summary>
    /// <returns><see langword="true"/> if the click was on an option, whether or not it changed anything.</returns>
    private bool ClickOption()
    {
        if (_editor is null || _selected is not { } cell)
            return false;

        PanelWidget? hit = Options.Widgets.FirstOrDefault(widget => (widget.Kind != PanelWidgetKind.Icon || widget.Option.Length > 0) && widget.Area.Contains(_pointer));
        if (hit is null)
            return false;

        if (hit.Option == FloorOptions.Teleporter)
        {
            // Cut a teleporter the cell has; otherwise start one here, or cancel the one being started.
            _focus = null;
            if (_editor.IsOn(FloorOptions.Teleporter, cell.X, cell.Y))
                _editor.Toggle(FloorOptions.Teleporter, cell.X, cell.Y);
            else
                _pairFrom = _pairFrom is null ? cell : null;
            return true;
        }

        if (hit.Option == FloorOptions.Key)
        {
            // Placing a key asks for its door next; clicking the icon again while waiting cancels, and on a key it takes the key away.
            _focus = null;
            if (_keyFrom is not null)
                _keyFrom = null;
            else if (_editor.IsOn(FloorOptions.Key, cell.X, cell.Y))
                _editor.Toggle(FloorOptions.Key, cell.X, cell.Y);
            else if (_editor.Toggle(FloorOptions.Key, cell.X, cell.Y))
                _keyFrom = cell;
            else
                _label = _settings.Text.Refused;
            return true;
        }

        if (hit.Kind is PanelWidgetKind.Check or PanelWidgetKind.Icon)
        {
            if (!_editor.Toggle(hit.Option, cell.X, cell.Y))
            {
                _label = _settings.Text.Refused;
                _focus = null;
                return true;
            }

            if (FloorOptions.WithText.Contains(hit.Option) && _editor.IsOn(hit.Option, cell.X, cell.Y))
                Focus(hit.Option, cell);
            else
                _focus = null;
        }
        else if (hit.Kind == PanelWidgetKind.Choice)
        {
            _focus = null;
            _dropdownOpen = _editor.IsOn(hit.Option, cell.X, cell.Y);
        }
        else if (_editor.IsOn(hit.Option, cell.X, cell.Y))
        {
            Focus(hit.Option, cell);
        }

        return true;
    }

    /// <summary>The list under a combat's box: a row for Random and one for each mob, kept inside the window.</summary>
    /// <returns>The list's area and the area of each row, or <see langword="null"/> if the options show no combat box.</returns>
    private (Rectangle Panel, Rectangle[] Rows)? DropdownLayout()
    {
        (List<PanelWidget> widgets, int rowHeight) = Options;
        if (widgets.FirstOrDefault(widget => widget.Kind == PanelWidgetKind.Choice && widget.Option == FloorOptions.Combat) is not { } box)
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
        if (_editor is null || _selected is not { } cell || DropdownLayout() is not { } layout)
            return;

        int index = Array.FindIndex(layout.Rows, row => row.Contains(_pointer));
        if (index >= 0)
            _editor.SetText(FloorOptions.Combat, cell.X, cell.Y, index == 0 ? FloorOptions.RandomMob : _mobs[index - 1].Id);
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
        foreach (char typed in input.Typed ?? "")
        {
            if (_buffer.Length < MaxTextLength)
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
                _buffer = _buffer[..^1];
                changed = true;
            }
        }
        else
        {
            _backHeld = 0;
        }

        if (changed)
            _editor.SetText(_focus, cell.X, cell.Y, _buffer);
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

    /// <summary>Acts on a click on the floor bar: the box opens the list of floors, "+" inserts a floor below the chosen one and "-" removes it, after a question.</summary>
    /// <returns><see langword="true"/> if the click was on the bar.</returns>
    private bool ClickFloorBar()
    {
        (Rectangle plus, Rectangle box, Rectangle minus, _) = FloorBar;
        MapEditorPromptText words = _settings.Text.Prompt;
        if (_floors.Count == 0 || !(plus.Contains(_pointer) || box.Contains(_pointer) || minus.Contains(_pointer)))
            return false;

        if (box.Contains(_pointer))
        {
            _floorsOpen = true;
            _floorScrollLine = FloorList.FirstLineShowing(Math.Max(0, LoadedFloorIndex));
        }
        else if (plus.Contains(_pointer) && ChosenFloor is { } below)
        {
            _prompt = new Prompt(words.Insert.Replace("{0}", below.Name),
                [(words.Yes, () => GuardUnsaved(() => Insert(below))), (words.No, () => { })]);
        }
        else if (minus.Contains(_pointer) && CanRemoveFloor && ChosenFloor is { } doomed)
        {
            _prompt = new Prompt(words.Remove.Replace("{0}", doomed.Name),
                [(words.Yes, () => GuardUnsaved(() => Remove(doomed))), (words.No, () => { })]);
        }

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
            (words.Discard, () => { _edits.Clear(); next(); }),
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
        _selected = null;
        _pairFrom = null;
        _keyFrom = null;
        _focus = null;
        _label = "";
    }

    /// <summary>Inserts a blank floor below a floor, then shows again the floor that was on the grid.</summary>
    /// <param name="entry">The floor to insert below.</param>
    private void Insert(FloorEntry entry)
    {
        int? shown = _editor?.Number;
        try
        {
            FloorLibrary.Insert(_data, _settings.FloorsFolder, entry.Number, _gridCells);
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _label = $"{_settings.Text.Prompt.Failed} {problem.Message}";
        }

        _floors = FloorLibrary.List(_data, _settings.FloorsFolder);
        if (shown is { } number)
            Reopen(FloorLibrary.AfterInsert(number, entry.Number));
    }

    /// <summary>Removes a floor, then shows again the floor that was on the grid, if it is still there.</summary>
    /// <param name="entry">The floor to remove.</param>
    private void Remove(FloorEntry entry)
    {
        int? shown = _editor?.Number;
        try
        {
            FloorLibrary.Remove(_data, _settings.FloorsFolder, entry.Number);
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            _label = $"{_settings.Text.Prompt.Failed} {problem.Message}";
        }

        _floors = FloorLibrary.List(_data, _settings.FloorsFolder);
        if (shown is { } number)
            Reopen(_floors.Any(floor => floor.Number == FloorLibrary.AfterRemove(number, entry.Number)) ? FloorLibrary.AfterRemove(number, entry.Number) : null);
    }

    /// <summary>Loads a floor file onto the grid, or shows what is wrong with it.</summary>
    /// <param name="file">The file's path inside AppData.</param>
    private void LoadFile(string file)
    {
        _selected = null;
        _pairFrom = null;
        _keyFrom = null;
        _focus = null;
        try
        {
            _editor = _edits.Open(_data, file, _gridCells);
            _loadedFile = file;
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
        // The off-white goes on a little past the grid, so a floor's black outside walls show against the black window.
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
            clip.Inflate(_art.LineWidth, _art.LineWidth);
        }

        _device.ScissorRectangle = Rectangle.Intersect(_device.Viewport.Bounds, clip);
        _sprites.Begin(samplerState: SamplerState.LinearClamp, rasterizerState: _clipped);
        DrawGrid(grid);
        if (_editor is not null)
            DrawFloor(grid, _editor, _view);
        if (_selected is { } link && _editor is not null)
        {
            DrawTeleporterLink(grid, _editor, link);
            DrawKeyLink(grid, _editor, link);
        }

        (int Column, int Row)? hovered = _prompt is not null ? null : _view.CellAt(grid, _pointer);
        if (hovered is { } at)
            _rounded.Outline(_sprites, _view.Cell(grid, at.Column, at.Row), 0, 2, _settings.HoverColor);
        if (_selected is { } cell && _editor is not null)
            _rounded.Outline(_sprites, CellArea(grid, _editor, cell), 0, 3, _settings.SelectedColor);
        if (_keyFrom is { } keyCell && _editor is not null)
            _rounded.Outline(_sprites, CellArea(grid, _editor, keyCell), 0, 3, _settings.FocusColor);
        if (_pairFrom is { } first && _editor is not null)
            _rounded.Outline(_sprites, CellArea(grid, _editor, first), 0, 3, _settings.FocusColor);

        _sprites.End();
        _art.SetGridHeight(grid.Height);
        _sprites.Begin(samplerState: SamplerState.LinearClamp);

        // The columns stop at the strip that holds the numbers.
        Rectangle left = MapEditorLayout.LeftColumn(WindowWidth, WindowHeight);
        int stripRight = grid.Right + _settings.GridNumberMargin;
        _art.Rect(_sprites, new Rectangle(0, 0, left.Right + left.X, WindowHeight), _settings.LeftColumnColor);
        _art.Rect(_sprites, new Rectangle(stripRight, 0, WindowWidth - stripRight, WindowHeight), _settings.RightColumnColor);
        DrawGridNumbers(grid);
        DrawReadyButton(CloseButton, _settings.Text.Close, true);
        DrawLabel();
        if (_editor is not null)
            DrawMiniMap(grid, _editor);
        DrawFloors();
        if (_selected is not null)
            DrawOptions();
        if (_floorsOpen)
            DrawFloorList();
        if (_dropdownOpen)
            DrawDropdown();
        if (_selected is not null && !_dropdownOpen && !_floorsOpen && _prompt is null)
            DrawTooltip();
        if (hovered is { } over && !_dropdownOpen && !_floorsOpen && _prompt is null)
            DrawCellTooltip(over);
        if (_prompt is not null)
            DrawPrompt();

        _sprites.End();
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

    /// <summary>Draws the thin grey lines between the squares in view.</summary>
    /// <param name="grid">The grid's area.</param>
    private void DrawGrid(Rectangle grid)
    {
        int cells = _view.Cells;
        int line = _art.LineWidth;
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
    /// Draws the whole floor small above the floor bar, placed on it as on the grid, and outlines the part the grid shows
    /// while it is zoomed in.
    /// </summary>
    /// <param name="grid">The grid's area, whose height the art goes back to.</param>
    /// <param name="editor">The floor.</param>
    private void DrawMiniMap(Rectangle grid, FloorEditor editor)
    {
        Rectangle map = MapEditorLayout.MiniMap(WindowWidth, WindowHeight);
        _art.SetGridHeight(map.Height);
        _art.Rect(_sprites, map, _settings.GridColor);
        DrawFloor(map, editor, MapEditorView.Whole(_gridCells));
        _rounded.Outline(_sprites, map, 0, 1, _settings.GridLineColor);
        if (_view.IsZoomed)
            _rounded.Outline(_sprites, _view.AreaIn(map), 0, _settings.MiniMapViewWidth, _settings.MiniMapViewColor);
        _art.SetGridHeight(grid.Height);
    }

    /// <summary>Draws a floor with its lower left cell in the lower left of the grid's cells: the cells, then the walls and doors between them.</summary>
    /// <param name="grid">The area drawn in: the grid's, or the mini-map's.</param>
    /// <param name="editor">The floor.</param>
    /// <param name="view">The part of the grid's cells that the area shows.</param>
    private void DrawFloor(Rectangle grid, FloorEditor editor, MapEditorView view)
    {
        int line = _art.LineWidth;
        for (int y = 0; y < editor.Height; y++)
        {
            for (int x = 0; x < editor.Width; x++)
            {
                (int column, int row) = MapEditorLayout.GridCell(_gridCells, editor.Width, editor.Height, x, y);
                if (view.Shows(column, row))
                    _art.DrawCell(_sprites, view.Cell(grid, column, row), CellLook.Of(editor, x, y));
            }
        }

        // Each edge is drawn from the cell it belongs to, and the far edges of the floor from the last column and row.
        for (int y = 0; y < editor.Height; y++)
        {
            for (int x = 0; x < editor.Width; x++)
            {
                (int column, int row) = MapEditorLayout.GridCell(_gridCells, editor.Width, editor.Height, x, y);
                Rectangle cell = view.Cell(grid, column, row);
                DrawEdge(editor, x, y, Facing.North, new Point(cell.X, cell.Y), true, cell.Width);
                DrawEdge(editor, x, y, Facing.West, new Point(cell.X, cell.Y), false, cell.Height);
                // The floor's outside walls are twice as thick: the far ones are moved back by a line so they stay inside the
                // floor, and by another where they meet the grid's last line.
                bool shown = view.Shows(column, row);
                if (x == editor.Width - 1)
                    DrawEdge(editor, x, y, Facing.East, new Point((shown ? Math.Min(cell.Right, grid.Right - line) : cell.Right) - line, cell.Y), false, cell.Height);
                if (y == editor.Height - 1)
                    DrawEdge(editor, x, y, Facing.South, new Point(cell.X, (shown ? Math.Min(cell.Bottom, grid.Bottom - line) : cell.Bottom) - line), true, cell.Width);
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
    private void DrawEdge(FloorEditor editor, int x, int y, Facing side, Point start, bool horizontal, int length)
    {
        bool outside = side switch
        {
            Facing.North => y == 0,
            Facing.West => x == 0,
            Facing.East => x == editor.Width - 1,
            _ => y == editor.Height - 1,
        };
        DungeonEdge edge = editor.EdgeAt(x, y, side);
        _art.DrawEdge(_sprites, start, horizontal, length, edge, editor.IsHidden(x, y, side),
            outside && edge == DungeonEdge.Wall ? 2 * _art.LineWidth : 0);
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

    /// <summary>Draws what is known about the grid cell under the pointer, one fact to a line, in a small tooltip below and right of the pointer.</summary>
    /// <param name="hovered">The grid cell under the pointer.</param>
    private void DrawCellTooltip((int Column, int Row) hovered)
    {
        List<string> lines = MapEditorInfo.Describe(_settings.Text, _editor, _gridCells, hovered.Column, hovered.Row);
        if (lines.Count == 0)
            return;

        float size = InfoTextSize;
        float lineHeight = size * _font.LineHeightFraction * 1.15f;
        int pad = Math.Max(3, (int)(size * 0.35f));
        int width = (int)MathF.Ceiling(lines.Max(line => _font.Width(line, size))) + 2 * pad;
        var box = new Rectangle(0, 0, width, (int)MathF.Ceiling(lines.Count * lineHeight) + 2 * pad);
        // Below and right of the pointer, or the other side of it where the window ends.
        box.X = _pointer.X + 16 + box.Width <= WindowWidth ? _pointer.X + 16 : Math.Max(0, _pointer.X - 8 - box.Width);
        box.Y = Math.Clamp(_pointer.Y + 16, 0, Math.Max(0, WindowHeight - box.Height));
        _rounded.Fill(_sprites, box, 3, _settings.TooltipColor);
        _rounded.Outline(_sprites, box, 3, 1, _settings.ButtonBorderColor);
        for (int i = 0; i < lines.Count; i++)
            _font.DrawLeft(_sprites, lines[i], new Vector2(box.X + pad, box.Y + pad + i * lineHeight), size, _settings.TooltipTextColor, box.Width);
    }

    /// <summary>Draws the options for the selected cell in the right column.</summary>
    private void DrawOptions()
    {
        if (_editor is null || _selected is not { } cell)
            return;

        (List<PanelWidget> widgets, int rowHeight) = Options;
        float size = rowHeight * _settings.PanelTextFraction;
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

                    if (widget.Option.Length > 0)
                    {
                        // An icon that is an option itself is outlined while the cell has it, and lightly while the pointer is over it.
                        if (_editor.IsOn(widget.Option, cell.X, cell.Y) || (widget.Option == FloorOptions.Teleporter && _pairFrom is not null) || (widget.Option == FloorOptions.Key && _keyFrom is not null))
                            _rounded.Outline(_sprites, swatch, 0, _settings.IconBorderWidth + 3, _settings.SelectedColor);
                        else if (_prompt is null && swatch.Contains(_pointer))
                            _rounded.Outline(_sprites, swatch, 0, _settings.IconBorderWidth + 2, _settings.HoverColor);
                    }

                    // The border goes last, so it stays on the edge over the selected and hover outlines, which show just inside it.
                    _rounded.Outline(_sprites, swatch, 0, _settings.IconBorderWidth, _settings.IconOutlineColor);

                    break;
                case PanelWidgetKind.Check:
                    Rectangle box = widget.Area;
                    if (_editor.IsOn(widget.Option, cell.X, cell.Y))
                        _rounded.Fill(_sprites, box, 0, _settings.CheckColor);
                    _rounded.Outline(_sprites, box, 0, 1, _settings.ButtonBorderColor);
                    _font.DrawLeft(_sprites, widget.Label, new Vector2(box.Right + 4, textTop), size, _settings.LeftColumnTextColor,
                        widget.Area.Right - box.Right - 6);
                    break;
                case PanelWidgetKind.Choice:
                    bool choosable = _editor.IsOn(widget.Option, cell.X, cell.Y);
                    var choice = new Rectangle(widget.Area.X + 1, widget.Area.Y + 2, widget.Area.Width - 2, widget.Area.Height - 4);
                    _rounded.Fill(_sprites, choice, 0, _dropdownOpen && choosable ? _settings.FocusColor : _settings.TextBoxColor);
                    _rounded.Outline(_sprites, choice, 0, 1, choosable ? _settings.ButtonBorderColor : _settings.GridLineColor);
                    if (choosable)
                    {
                        _font.DrawLeft(_sprites, MobLabel(_editor.TextOf(widget.Option, cell.X, cell.Y)), new Vector2(choice.X + 3, textTop), size,
                            _settings.TextColor, choice.Width - 6 - size);
                        _font.DrawMiddle(_sprites, "v", new Vector2(choice.Right - size * 0.7f, choice.Center.Y), size, _settings.DimTextColor);
                    }

                    break;
                default:
                    bool enabled = _editor.IsOn(widget.Option, cell.X, cell.Y);
                    bool focused = enabled && _focus == widget.Option;
                    var field = new Rectangle(widget.Area.X + 1, widget.Area.Y + 2, widget.Area.Width - 2, widget.Area.Height - 4);
                    _rounded.Fill(_sprites, field, 0, focused ? _settings.FocusColor : _settings.TextBoxColor);
                    _rounded.Outline(_sprites, field, 0, 1, enabled ? _settings.ButtonBorderColor : _settings.GridLineColor);
                    string text = focused ? _buffer + "_" : enabled ? _editor.TextOf(widget.Option, cell.X, cell.Y) : "";
                    _font.DrawLeft(_sprites, text, new Vector2(field.X + 3, textTop), size, _settings.TextColor, field.Width - 6);
                    break;
            }
        }
    }

    /// <summary>Draws the tooltip of the icon under the pointer, to the left of the pointer so it stays over the grid, not off the window.</summary>
    private void DrawTooltip()
    {
        (List<PanelWidget> widgets, int rowHeight) = Options;
        PanelWidget? icon = widgets.FirstOrDefault(widget => widget.Icon is not null && widget.Area.Contains(_pointer));
        if (icon?.Icon is null || !_settings.Text.Tooltips.TryGetValue(icon.Icon.Key, out string? words))
            return;

        float size = rowHeight * _settings.PanelTextFraction;
        int pad = Math.Max(3, (int)(size * 0.35f));
        var box = new Rectangle(0, 0, (int)MathF.Ceiling(_font.Width(words, size)) + 2 * pad, (int)(size * _font.LineHeightFraction) + 2 * pad);
        box.X = Math.Clamp(_pointer.X - box.Width - 8, 0, Math.Max(0, WindowWidth - box.Width));
        box.Y = Math.Clamp(_pointer.Y - box.Height / 2, 0, Math.Max(0, WindowHeight - box.Height));
        _rounded.Fill(_sprites, box, 3, _settings.TooltipColor);
        _rounded.Outline(_sprites, box, 3, 1, _settings.ButtonBorderColor);
        _font.DrawLeft(_sprites, words, new Vector2(box.X + pad, box.Y + pad), size, _settings.TooltipTextColor, box.Width);
    }

    /// <summary>Draws the list of mobs under a combat's box, the one picked marked and the row under the pointer lighter.</summary>
    private void DrawDropdown()
    {
        if (_editor is null || _selected is not { } cell || DropdownLayout() is not { } layout)
            return;

        _rounded.Fill(_sprites, layout.Panel, 0, _settings.PanelColor);
        string picked = _editor.TextOf(FloorOptions.Combat, cell.X, cell.Y);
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
        DrawFloorStep(plus, _settings.Text.Insert, ChosenFloor is not null);
        DrawFloorStep(minus, _settings.Text.Remove, CanRemoveFloor);
        DrawReadyButton(save, _settings.Text.Save, _canSave);

        float size = ControlTextSize(box);
        _rounded.Fill(_sprites, box, 3, _floorsOpen ? _settings.ControlSelectedColor
            : _prompt is null && box.Contains(_pointer) ? _settings.ControlHoverColor : _settings.ControlColor);
        string chosen = _floors.FirstOrDefault(floor => floor.File == _loadedFile) is { } shown ? FloorName(shown) : "";
        _controlFont.DrawLeft(_sprites, chosen, new Vector2(box.X + 6, box.Center.Y - size * _controlFont.LineHeightFraction / 2), size,
            _settings.ControlTextColor, box.Width - 10 - size);
        _controlFont.DrawMiddle(_sprites, "v", new Vector2(box.Right - size * 0.6f, box.Center.Y), size, _settings.ControlDimTextColor);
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
            _rounded.Fill(_sprites, list.Thumb, list.Thumb.Width / 2, _settings.ControlDimTextColor);
        }

        for (int i = 0; i < list.Rows.Length; i++)
        {
            Rectangle row = list.Rows[i];
            FloorEntry entry = _floors[list.FirstFloor + i];
            if (entry.File == _loadedFile)
                _rounded.Fill(_sprites, row, 0, _settings.ControlSelectedColor);
            else if (_prompt is null && row.Contains(_pointer))
                _rounded.Fill(_sprites, row, 0, _settings.ControlHoverColor);

            _controlFont.DrawLeft(_sprites, FloorName(entry), new Vector2(row.X + 6, row.Center.Y - size * _controlFont.LineHeightFraction / 2), size,
                _settings.ControlTextColor, row.Width - 8);
        }

        _rounded.Outline(_sprites, list.Area, 0, 1, _settings.ControlSelectedColor);
    }

    /// <summary>The words for a floor: "Level #", or the file's name when the file could not be read; "*" follows while it has unsaved changes.</summary>
    /// <param name="entry">The floor.</param>
    /// <returns>The words.</returns>
    private string FloorName(FloorEntry entry) =>
        (entry.Number > 0 ? _settings.Text.Level.Replace("{0}", entry.Number.ToString()) : entry.Name) + (_edits.IsChanged(entry.File) ? " *" : "");

    /// <summary>Draws the "+" or "-" button of the floor bar.</summary>
    /// <param name="button">The button's area.</param>
    /// <param name="symbol">The symbol.</param>
    /// <param name="enabled">Whether the button works; a button that does not is drawn dim.</param>
    private void DrawFloorStep(Rectangle button, string symbol, bool enabled) =>
        DrawControl(button, symbol, _settings.ControlColor, enabled ? _settings.ControlHoverColor : _settings.ControlColor,
            enabled ? _settings.ControlTextColor : _settings.ControlDimTextColor);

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

    /// <summary>Draws a small control with its words in the middle, in its hover colour under the pointer unless a question or the floor list is open.</summary>
    /// <param name="button">The control's area.</param>
    /// <param name="words">The words.</param>
    /// <param name="fill">The background.</param>
    /// <param name="hover">The background under the pointer.</param>
    /// <param name="text">The words' colour.</param>
    private void DrawControl(Rectangle button, string words, Color fill, Color hover, Color text)
    {
        _rounded.Fill(_sprites, button, 3, _prompt is null && !_floorsOpen && button.Contains(_pointer) ? hover : fill);
        _controlFont.DrawMiddle(_sprites, words, button.Center.ToVector2(), ControlTextSize(button), text, button.Width - 6);
    }

    /// <summary>The size of a control's words.</summary>
    /// <param name="control">The control's area.</param>
    /// <returns>The text size.</returns>
    private float ControlTextSize(Rectangle control) => control.Height * _settings.ControlTextFraction;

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

/// <summary>The picture beside an option's tick boxes: a swatch of a tile or an edge.</summary>
/// <param name="Key">Its name in <c>tooltips</c> in the editor's settings, where its tooltip is.</param>
/// <param name="Tile">The tile it shows, or <see cref="EditorTile.Empty"/> if it shows an edge.</param>
/// <param name="Edge">The edge it shows, if it shows one.</param>
/// <param name="Hidden">Whether the edge is a hidden door.</param>
internal sealed record PanelIcon(string Key, EditorTile Tile, DungeonEdge Edge = DungeonEdge.Open, bool Hidden = false);

/// <summary>Says in words what a grid cell holds.</summary>
internal static class MapEditorInfo
{
    /// <summary>Lists the facts about a grid cell, one to a line.</summary>
    /// <param name="text">The words to use.</param>
    /// <param name="editor">The floor, if one is loaded.</param>
    /// <param name="cells">The number of cells across and down the grid.</param>
    /// <param name="column">The grid column.</param>
    /// <param name="row">The grid row from the top.</param>
    /// <returns>
    /// The lines: the cell's place on the floor, its kind, its four edges, its teleporter, whether the party starts there, and
    /// what is noted on it; none when no floor is loaded or the grid cell is off the floor.
    /// </returns>
    public static List<string> Describe(MapEditorText text, FloorEditor? editor, int cells, int column, int row)
    {
        MapEditorInfoText words = text.Info;
        if (editor is null)
            return [];

        (int x, int y) = MapEditorLayout.FloorCell(cells, editor.Width, editor.Height, column, row);
        if (!editor.InFloor(x, y))
            return [];

        CellMarks? marks = editor.MarksAt(x, y);
        string kind = editor.CellAt(x, y).ToString().ToUpperInvariant();
        if (marks?.Rotator is { } rotator)
            kind += $" {rotator}";

        string Edge(Facing side) =>
            (editor.IsHidden(x, y, side) ? $"{words.Hidden} " : "") + editor.EdgeAt(x, y, side).ToString().ToUpperInvariant();
        var lines = new List<string>
        {
            $"{words.Cell} {x}, {y}",
            $"{words.Type} {kind}",
            $"{words.North} {Edge(Facing.North)}   {words.East} {Edge(Facing.East)}",
            $"{words.South} {Edge(Facing.South)}   {words.West} {Edge(Facing.West)}",
            $"{words.Teleporter} {(marks?.Partner is { } partner ? $"{partner.X}, {partner.Y}" : words.None)}",
        };
        if (editor.KeyDoorOf(x, y) is { } keyDoor || editor.CellAt(x, y) == DungeonCell.Key)
            lines.Add($"{words.Opens} {(editor.KeyDoorOf(x, y) is { } door ? $"{door.X}, {door.Y} {SideWord(words, door.Side)}" : words.None)}");

        if (editor.Start.X == x && editor.Start.Y == y)
            lines.Add($"{words.Start} {editor.Start.Facing.ToString().ToUpperInvariant()}");

        var noted = new List<string>();
        if (marks?.MagicSeal == true)
            noted.Add(text.Panel.MagicSeal);
        if (marks?.Message is not null)
            noted.Add(text.Panel.Message);
        if (marks?.Comment is not null)
            noted.Add(text.Panel.Comment);
        if (marks?.Combat is not null)
            noted.Add(text.Panel.Combat);
        if (marks?.SpecialEvent == true)
            noted.Add(text.Panel.SpecialEvent);
        if (noted.Count > 0)
            lines.Add($"{words.Notes} {string.Join(", ", noted)}");

        return lines;
    }

    private static string SideWord(MapEditorInfoText words, Facing side) => side switch
    {
        Facing.North => words.North,
        Facing.East => words.East,
        Facing.South => words.South,
        _ => words.West,
    };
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
internal sealed record PanelWidget(PanelWidgetKind Kind, string Option, string Label, Rectangle Area, PanelIcon? Icon = null);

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

    /// <summary>The mini-map: a square as wide as the space left of the grid, at the top of it.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <returns>The mini-map's area.</returns>
    public static Rectangle MiniMap(int width, int height)
    {
        Rectangle column = LeftColumn(width, height);
        return new Rectangle(column.X, (int)(height * 0.02f), column.Width, column.Width);
    }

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
        const int Gap = 3;
        Rectangle column = LeftColumn(width, height);
        int rowHeight = RowHeight(height, rowFraction);
        int top = MiniMap(width, height).Bottom + 2 * Gap;
        int wide = Math.Max(1, (column.Width - 2 * rowHeight - 3 * Gap) / 2);
        var plus = new Rectangle(column.X, top, rowHeight, rowHeight);
        var box = new Rectangle(plus.Right + Gap, top, wide, rowHeight);
        var minus = new Rectangle(box.Right + Gap, top, rowHeight, rowHeight);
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

    /// <summary>The space to the right of the grid, with a small gap from it and from the window's edge, where the options go.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <returns>The area, starting level with the Load button's top.</returns>
    public static Rectangle RightColumn(int width, int height)
    {
        Rectangle grid = Grid(width, height);
        int gap = Math.Max(4, height / 60);
        return new Rectangle(grid.Right + gap, (int)(height * 0.05f), Math.Max(1, width - grid.Right - 2 * gap), Math.Max(1, height - (int)(height * 0.1f)));
    }

    /// <summary>The space for the options of the selected cell: the whole right column.</summary>
    /// <param name="width">The window's width.</param>
    /// <param name="height">The window's height.</param>
    /// <returns>The area.</returns>
    public static Rectangle OptionsArea(int width, int height) => RightColumn(width, height);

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
    /// </summary>
    /// <param name="area">The area for the options.</param>
    /// <param name="compassPerRow">How many compass blocks stand side by side.</param>
    /// <param name="iconSide">The side of an icon.</param>
    /// <param name="boxSide">The side of a tick box.</param>
    /// <param name="boxGap">The distance from a compass icon to its tick boxes.</param>
    /// <returns>The widgets, and the height of a plain line.</returns>
    public static (List<PanelWidget> Widgets, int RowHeight) PanelWidgets(Rectangle area, int compassPerRow, int iconSide, int boxSide, int boxGap)
    {
        var widgets = new List<PanelWidget>();
        int rowHeight = iconSide + 2 * Pad;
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
                        widgets.Add(new PanelWidget(kind, option, "", new Rectangle(x, y + Pad, iconSide, iconSide), icon));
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
                widgets.Add(new PanelWidget(PanelWidgetKind.Check, FloorOptions.ForSide(kind, Facing.North), "", Box(boxX, y)));
                widgets.Add(new PanelWidget(PanelWidgetKind.Check, FloorOptions.ForSide(kind, Facing.West), "", Box(x, boxY)));
                widgets.Add(new PanelWidget(PanelWidgetKind.Icon, "", "", new Rectangle(iconX, iconY, iconSide, iconSide), icon));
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
            y += blockSide + Pad;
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
        Row(Icon(Tile("messageSign", EditorTile.Message)), Icon(Tile("messagePost", EditorTile.MessagePost)), Check(FloorOptions.Message), Box(PanelWidgetKind.Text, FloorOptions.Message));
        Row(Icon(Tile("comment", EditorTile.Comment)), Check(FloorOptions.Comment), Box(PanelWidgetKind.Text, FloorOptions.Comment));
        Row(Icon(Tile("key", EditorTile.Key), FloorOptions.Key), Icon(Tile("chest", EditorTile.Chest), FloorOptions.Chest));
        Row(Icon(Tile("combat", EditorTile.Combat), FloorOptions.Combat), Box(PanelWidgetKind.Choice, FloorOptions.Combat));
        Row(Icon(Tile("specialEvent", EditorTile.SpecialEvent)), Check(FloorOptions.SpecialEvent));
        Row(Icon(Tile("teleporter", EditorTile.Teleporter), FloorOptions.Teleporter));
        return (widgets, rowHeight);
    }

    /// <summary>The area of a grid cell. Cell edges are rounded from the grid's own size, so the cells fill it exactly.</summary>
    /// <param name="grid">The grid's area.</param>
    /// <param name="cells">The number of cells across and down.</param>
    /// <param name="column">The column, from 0 at the left.</param>
    /// <param name="row">The row, from 0 at the top.</param>
    /// <returns>The cell's area.</returns>
    public static Rectangle Cell(Rectangle grid, int cells, int column, int row)
    {
        int left = grid.X + (int)MathF.Round(column * (float)grid.Width / cells);
        int right = grid.X + (int)MathF.Round((column + 1) * (float)grid.Width / cells);
        int top = grid.Y + (int)MathF.Round(row * (float)grid.Height / cells);
        int bottom = grid.Y + (int)MathF.Round((row + 1) * (float)grid.Height / cells);
        return new Rectangle(left, top, right - left, bottom - top);
    }

    /// <summary>Finds the grid cell under a point.</summary>
    /// <param name="grid">The grid's area.</param>
    /// <param name="cells">The number of cells across and down.</param>
    /// <param name="point">The point in the window.</param>
    /// <returns>The cell's column and row, or <see langword="null"/> if the point is outside the grid.</returns>
    public static (int Column, int Row)? CellAt(Rectangle grid, int cells, Point point)
    {
        if (!grid.Contains(point))
            return null;

        int column = Math.Min(cells - 1, (point.X - grid.X) * cells / grid.Width);
        int row = Math.Min(cells - 1, (point.Y - grid.Y) * cells / grid.Height);
        return (column, row);
    }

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
