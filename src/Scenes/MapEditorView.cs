// 261208_code
// 261208_documentation

using Microsoft.Xna.Framework;

namespace Dungine.Scenes;

/// <summary>
/// The part of the Dungeon Crawler Map Editor's square grid that is on screen: all of it, or, zoomed in, a smaller square
/// of its cells filling the same area. It needs nothing but numbers.
/// </summary>
/// <param name="Total">The cells across and down the whole grid.</param>
/// <param name="Cells">The cells across and down that are shown.</param>
/// <param name="FirstColumn">The grid column at the left of the view.</param>
/// <param name="FirstRow">The grid row at the top of the view.</param>
internal readonly record struct MapEditorView(int Total, int Cells, int FirstColumn, int FirstRow)
{
    /// <summary>The view of the whole grid.</summary>
    /// <param name="total">The cells across and down the grid.</param>
    /// <returns>The view.</returns>
    public static MapEditorView Whole(int total) => new(total, total, 0, 0);

    /// <summary>Says whether the view is closer than the whole grid.</summary>
    public bool IsZoomed => Cells < Total;

    /// <summary>The area of a grid cell in the window; a cell out of view lies outside the grid's area.</summary>
    /// <param name="grid">The grid's area.</param>
    /// <param name="column">The grid column.</param>
    /// <param name="row">The grid row.</param>
    /// <returns>The cell's area.</returns>
    public Rectangle Cell(Rectangle grid, int column, int row) => MapEditorLayout.Cell(grid, Cells, column - FirstColumn, row - FirstRow);

    /// <summary>Finds the grid cell under a point.</summary>
    /// <param name="grid">The grid's area.</param>
    /// <param name="point">The point in the window.</param>
    /// <returns>The cell's column and row, or <see langword="null"/> if the point is outside the grid.</returns>
    public (int Column, int Row)? CellAt(Rectangle grid, Point point) =>
        MapEditorLayout.CellAt(grid, Cells, point) is { } at ? (at.Column + FirstColumn, at.Row + FirstRow) : null;

    /// <summary>Says whether a grid cell is in view.</summary>
    /// <param name="column">The grid column.</param>
    /// <param name="row">The grid row.</param>
    /// <returns><see langword="true"/> if it is shown.</returns>
    public bool Shows(int column, int row) =>
        column >= FirstColumn && column < FirstColumn + Cells && row >= FirstRow && row < FirstRow + Cells;

    /// <summary>The view after the grid is dragged: it moves with the pointer a whole cell at a time, and stops at the grid's edges.</summary>
    /// <param name="grid">The grid's area.</param>
    /// <param name="from">Where the drag began.</param>
    /// <param name="to">Where the pointer is now.</param>
    /// <returns>The view, counted from the view as it was when the drag began, which this is.</returns>
    public MapEditorView Dragged(Rectangle grid, Point from, Point to)
    {
        int cells = Cells, last = Total - Cells;
        int Moved(int first, int pixels, int length) => Math.Clamp(first - (int)MathF.Round(pixels * (float)cells / length), 0, last);
        return this with { FirstColumn = Moved(FirstColumn, to.X - from.X, grid.Width), FirstRow = Moved(FirstRow, to.Y - from.Y, grid.Height) };
    }

    /// <summary>Where the cells in view lie in a drawing of the whole grid, such as the mini-map.</summary>
    /// <param name="whole">The area the whole grid is drawn in.</param>
    /// <returns>The area of the cells in view.</returns>
    public Rectangle AreaIn(Rectangle whole)
    {
        Rectangle first = MapEditorLayout.Cell(whole, Total, FirstColumn, FirstRow);
        Rectangle last = MapEditorLayout.Cell(whole, Total, FirstColumn + Cells - 1, FirstRow + Cells - 1);
        return new Rectangle(first.X, first.Y, last.Right - first.X, last.Bottom - first.Y);
    }

    /// <summary>
    /// Zooms about a point of the grid: the cell under it stays under it, except where that would take the view past the
    /// grid's edge.
    /// </summary>
    /// <param name="grid">The grid's area.</param>
    /// <param name="point">The point, in the grid.</param>
    /// <param name="notches">Notches of the mouse wheel: above 0 zooms in, below 0 zooms out.</param>
    /// <param name="minCells">The fewest cells across the view can show.</param>
    /// <param name="step">The cells each notch takes from, or adds to, the view.</param>
    /// <returns>The new view.</returns>
    public MapEditorView Zoom(Rectangle grid, Point point, int notches, int minCells, int step)
    {
        if (CellAt(grid, point) is not { } under)
            return this;

        int total = Total;
        int cells = Math.Clamp(Cells - notches * step, Math.Min(minCells, total), total);
        int First(int cell, int offset, int length) => Math.Clamp(cell - MapEditorLayout.CellAlong(offset, length, cells), 0, total - cells);
        return new MapEditorView(total, cells, First(under.Column, point.X - grid.X, grid.Width), First(under.Row, point.Y - grid.Y, grid.Height));
    }
}
