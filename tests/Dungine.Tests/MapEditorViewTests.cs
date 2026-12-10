// 261208_code
// 261208_documentation

using Dungine.Scenes;
using Microsoft.Xna.Framework;
using Xunit;

namespace Dungine.Tests;

/// <summary>The zoom of the Dungeon Crawler Map Editor's grid.</summary>
public class MapEditorViewTests
{
    private static readonly Rectangle Grid = new(100, 20, 876, 876);

    /// <summary>The wheel zooms in a step a notch down to 8 by 8, and out again to the whole grid and no further.</summary>
    [Fact]
    public void ZoomStopsAtEightCellsAndAtTheWholeGrid()
    {
        MapEditorView view = MapEditorView.Whole(32);

        Assert.Equal(28, view.Zoom(Grid, Grid.Center, 1, 8, 4).Cells);
        MapEditorView close = view.Zoom(Grid, Grid.Center, 20, 8, 4);
        Assert.Equal(8, close.Cells);
        Assert.Equal(view, close.Zoom(Grid, Grid.Center, -20, 8, 4));
        Assert.Equal(view, view.Zoom(Grid, Grid.Center, -1, 8, 4));
    }

    /// <summary>The square under the pointer stays under it, anywhere on the grid, and the view stays on the grid.</summary>
    [Fact]
    public void TheSquareUnderThePointerStaysThere()
    {
        for (int x = Grid.X; x < Grid.Right; x += 25)
        {
            for (int y = Grid.Y; y < Grid.Bottom; y += 25)
            {
                var point = new Point(x, y);
                MapEditorView view = MapEditorView.Whole(32);
                (int Column, int Row)? under = view.CellAt(Grid, point);
                for (int notch = 0; notch < 6; notch++)
                {
                    view = view.Zoom(Grid, point, 1, 8, 4);
                    Assert.Equal(under, view.CellAt(Grid, point));
                    Assert.InRange(view.FirstColumn, 0, 32 - view.Cells);
                    Assert.InRange(view.FirstRow, 0, 32 - view.Cells);
                }
            }
        }
    }

    /// <summary>A zoomed view fills the grid with its own cells and puts the others outside it.</summary>
    [Fact]
    public void AZoomedViewShowsOnlyItsCells()
    {
        var view = new MapEditorView(32, 8, 4, 10);

        Assert.Equal(Grid.Location, view.Cell(Grid, 4, 10).Location);
        Assert.Equal(Grid.Right, view.Cell(Grid, 11, 10).Right);
        Assert.True(view.Shows(11, 17));
        Assert.False(view.Shows(12, 10));
        Assert.False(Grid.Intersects(view.Cell(Grid, 3, 10)));
        Assert.Equal((4, 10), view.CellAt(Grid, Grid.Location));
        Assert.Null(view.CellAt(Grid, new Point(Grid.Right, Grid.Y)));
    }

    /// <summary>On a drawing of the whole grid, such as the mini-map, the view covers the cells it shows.</summary>
    [Fact]
    public void ViewCoversItsCellsInADrawingOfTheWholeGrid()
    {
        var map = new Rectangle(10, 20, 320, 320);

        Assert.Equal(map, MapEditorView.Whole(32).AreaIn(map));
        Assert.Equal(new Rectangle(50, 100, 80, 80), new MapEditorView(32, 8, 4, 8).AreaIn(map));
        Assert.Equal(new Point(map.Right, map.Bottom), new Point(new MapEditorView(32, 8, 24, 24).AreaIn(map).Right, new MapEditorView(32, 8, 24, 24).AreaIn(map).Bottom));
    }

    /// <summary>A dragged view moves a cell for each cell the pointer moves, the other way, and stops at the grid's edges.</summary>
    [Fact]
    public void DraggedViewFollowsThePointerAndStopsAtTheEdges()
    {
        var grid = new Rectangle(0, 0, 800, 800);
        var view = new MapEditorView(32, 8, 10, 10);

        Assert.Equal(new MapEditorView(32, 8, 8, 13), view.Dragged(grid, new Point(400, 400), new Point(600, 100)));
        Assert.Equal(new MapEditorView(32, 8, 0, 24), view.Dragged(grid, new Point(0, 0), new Point(5000, -5000)));
        Assert.Equal(view, view.Dragged(grid, new Point(5, 5), new Point(40, 40)));
    }

    /// <summary>Every pixel of the grid, at any zoom, counts as the cell that is drawn there, including each cell's first and last pixel.</summary>
    [Theory]
    [InlineData(876, 32)]
    [InlineData(1000, 30)]
    [InlineData(877, 28)]
    [InlineData(500, 12)]
    public void EveryPixelIsTheCellDrawnThere(int side, int cells)
    {
        var grid = new Rectangle(101, 23, side, side);
        MapEditorView view = new(32, cells, 32 - cells, 1);
        for (int x = grid.X; x < grid.Right; x++)
        {
            for (int y = grid.Y; y < grid.Bottom; y += 7)
            {
                (int column, int row) = view.CellAt(grid, new Point(x, y))!.Value;
                Assert.True(view.Cell(grid, column, row).Contains(x, y), $"({x}, {y}) is not inside the cell drawn at {column}, {row}");
            }
        }
    }
}
