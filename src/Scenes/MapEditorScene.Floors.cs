// 261211_code
// 261211_documentation

using Dungine.Data;
using Dungine.Rules;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Dungine.Scenes;

/// <summary>
/// The map editor's floors: scrolling their list, panning and zooming the grid, the floor bar, tabs and list, the
/// questions it asks, and inserting, removing, loading and saving floors.
/// </summary>
internal sealed partial class MapEditorScene
{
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
}
