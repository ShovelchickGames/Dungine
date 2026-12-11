// 261211_code
// 261211_documentation

using Dungine.Rules;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Dungine.Scenes;

/// <summary>Drawing the map editor's grid: the floor, its edges, links, numbers and mini-map, the widgets and the tooltips.</summary>
internal sealed partial class MapEditorScene
{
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
    /// <param name="widgets">The widgets.</param>
    /// <param name="rowHeight">The height of a line.</param>
    /// <param name="palette">Whether they are the palette, rather than the options of a component.</param>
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
    /// <param name="area">The cell's area.</param>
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
}
