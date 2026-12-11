// 261211_code
// 261211_documentation

using Dungine.Rules;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Dungine.Scenes;

/// <summary>
/// The map editor's selected cell: keyboard shortcuts, clicks on the grid, the cell's options, the door and entrance
/// options, the list of mobs, and typing.
/// </summary>
internal sealed partial class MapEditorScene
{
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
}
