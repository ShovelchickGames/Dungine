// 261211_code
// 261211_documentation

using Dungine.Rules;

namespace Dungine.Scenes;

/// <summary>
/// The map editor's palette and painting: brushes and tools, painting by click and drag, rectangles, and undo and
/// redo.
/// </summary>
internal sealed partial class MapEditorScene
{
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

    /// <summary>Undoes or redoes a step of the floor shown, and says so if there is none.</summary>
    /// <param name="redo">Whether to redo; otherwise undo.</param>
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
}
