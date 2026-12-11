// 261210_code
// 261208_documentation

using Dungine.Data;
using Dungine.Rules;
using Dungine.Scenes;
using Microsoft.Xna.Framework;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests the Dungeon Crawler Map Editor's settings and the arithmetic of its layout.</summary>
public class MapEditorTests
{
    private static readonly string AppData = Path.Combine(AppContext.BaseDirectory, "AppData");

    /// <summary>The shipped settings load, name a real question, and the blank floor fits the grid.</summary>
    [Fact]
    public void ShippedEditorSettingsLoadAndTheBlankFloorFitsTheGrid()
    {
        using var data = new GameData(AppData);
        MapEditorSettings settings = data.Load<MapEditorSettings>("Genre/DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json").Validate("Genre/DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json");

        int most = DungeonLimits.Load(data).MaxFloorSize;
        Assert.Equal(32, most);
        Assert.True(File.Exists(Path.Combine(AppData, settings.Font)));
        Assert.Contains(settings.Question, data.Load<DialogSettings>("Game/Messages.json").Dialogs.Keys);
        BlankFloorSettings blank = data.Load<DungeonSettings>("Genre/DungeonCrawler/UI/DungeonCrawlerUI.json").BlankFloor;
        Assert.Equal((32, 32), (blank.Width, blank.Height));
        Assert.True(blank.Width <= most && blank.Height <= most, "the blank floor does not fit the grid");
    }

    /// <summary>The editor's window is 1440 by 920, cut down only on a desktop too small for it.</summary>
    [Fact]
    public void EditorWindowIsItsSizeWhereTheDesktopHasRoom()
    {
        using var data = new GameData(AppData);
        MapEditorSettings settings = data.Load<MapEditorSettings>("Genre/DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json");
        var wanted = new Point(settings.WindowWidth, settings.WindowHeight);

        Assert.Equal(new Point(1440, 920), wanted);
        Assert.Equal(wanted, WindowShape.Within(wanted, 1453, 920));
        Assert.Equal(new Point(1280, 700), WindowShape.Within(wanted, 1280, 700));
        Assert.Throws<InvalidDataException>(() => (settings with { WindowWidth = 100 }).Validate("editor.json"));
    }

    /// <summary>The grid is as tall as the window allows with a border round it for the outside walls to show against, and centred.</summary>
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1000, 700)]
    [InlineData(1440, 920)]
    [InlineData(1921, 1080)]
    public void GridIsAsTallAsTheWindowAndCentred(int width, int height)
    {
        Rectangle grid = MapEditorLayout.Grid(width, height);

        Assert.Equal(height - 2 * MapEditorLayout.GridMargin, grid.Height);
        Assert.Equal(grid.Height, grid.Width);
        Assert.Equal(MapEditorLayout.GridMargin, grid.Y);
        Assert.InRange(grid.X - (width - grid.Right), -1, 1);
    }

    [Fact]
    public void NumberStripsFitBetweenTheGridAndTheColumnsInTheWindow()
    {
        using var data = new GameData(AppData);
        MapEditorSettings settings = data.Load<MapEditorSettings>("Genre/DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json");
        Rectangle grid = MapEditorLayout.Grid(settings.WindowWidth, settings.WindowHeight, settings.GridNumberMargin);
        Rectangle outer = MapEditorLayout.Grid(settings.WindowWidth, settings.WindowHeight);

        Assert.Equal(outer.X + settings.GridNumberMargin, grid.X);
        Assert.Equal(outer.Right - settings.GridNumberMargin, grid.Right);
        Assert.True(grid.Y >= settings.GridNumberMargin && grid.Bottom + settings.GridNumberMargin <= settings.WindowHeight);
        // A 32-cell grid keeps cells big enough for two-digit numbers.
        Assert.True(grid.Width / 32 >= settings.GridNumberTextFraction * settings.WindowHeight * 2);
    }

    /// <summary>The cells tile the grid exactly, with no gaps or overlaps, even when the grid is not a multiple of 32.</summary>
    [Fact]
    public void CellsTileTheGridExactly()
    {
        var grid = new Rectangle(100, 0, 721, 721);

        Assert.Equal(grid.Location, MapEditorLayout.Cell(grid, 32, 0, 0).Location);
        Assert.Equal(grid.Right, MapEditorLayout.Cell(grid, 32, 31, 31).Right);
        Assert.Equal(grid.Bottom, MapEditorLayout.Cell(grid, 32, 31, 31).Bottom);
        for (int i = 0; i < 31; i++)
        {
            Assert.Equal(MapEditorLayout.Cell(grid, 32, i, 0).Right, MapEditorLayout.Cell(grid, 32, i + 1, 0).X);
            Assert.Equal(MapEditorLayout.Cell(grid, 32, 0, i).Bottom, MapEditorLayout.Cell(grid, 32, 0, i + 1).Y);
        }
    }

    /// <summary>A floor is centred in the grid, whatever its size, and the two mappings undo each other.</summary>
    [Fact]
    public void FloorIsCentredInTheGrid()
    {
        Assert.Equal((6, 6), MapEditorLayout.GridCell(32, 20, 20, 0, 0));
        Assert.Equal((25, 25), MapEditorLayout.GridCell(32, 20, 20, 19, 19));
        Assert.Equal((13, 13), MapEditorLayout.GridCell(32, 5, 5, 0, 0));
        Assert.Equal((0, 0), MapEditorLayout.GridCell(32, 32, 32, 0, 0));
        Assert.Equal((31, 31), MapEditorLayout.GridCell(32, 32, 32, 31, 31));
        Assert.Equal((6, 11), MapEditorLayout.GridCell(32, 20, 14, 0, 2));
        foreach ((int width, int height) in new[] { (20, 20), (7, 12), (32, 1), (1, 1) })
        {
            (int column, int row) = MapEditorLayout.GridCell(32, width, height, width - 1, height - 1);
            Assert.Equal((width - 1, height - 1), MapEditorLayout.FloorCell(32, width, height, column, row));
        }
    }

    /// <summary>The Close button is the size of the Save button, under it at the bottom of the space left of the grid.</summary>
    [Fact]
    public void CloseMatchesSaveAtTheBottom()
    {
        Rectangle grid = MapEditorLayout.Grid(1280, 720);
        Rectangle save = MapEditorLayout.FloorBar(1280, 720, 0.03f).Save;
        Rectangle close = MapEditorLayout.CloseButton(1280, 720, 0.03f);

        Assert.Equal(save.Size, close.Size);
        Assert.Equal(save.X, close.X);
        Assert.True(close.Y > save.Bottom && close.Bottom <= 720 && close.Right <= grid.X);
    }

    /// <summary>The mini-map is a square above the floor bar, as wide as its "+", box and "-".</summary>
    [Fact]
    public void MiniMapSitsAboveTheFloorBar()
    {
        (Rectangle plus, _, Rectangle minus, _) = MapEditorLayout.FloorBar(1280, 720, 0.03f);
        Rectangle map = MapEditorLayout.MiniMap(1280, 720, 0.03f);

        Assert.Equal(map.Width, map.Height);
        Assert.Equal((plus.X, minus.Right), (map.Left, map.Right));
        Assert.True(map.Y >= 0 && map.Bottom < plus.Y);
    }

    /// <summary>The square in the view's upper-left corner starts at the view's corner.</summary>
    [Fact]
    public void EditorCornerIsTheViewsUpperLeft()
    {
        Rectangle corner = DungeonScene.EditorCorner(new Rectangle(30, 20, 600, 400), 40);

        Assert.Equal(new Rectangle(30, 20, 40, 40), corner);
        Assert.True(corner.Contains(new Point(31, 21)));
        Assert.False(corner.Contains(new Point(70, 60)));
    }

    /// <summary>The cell under a point is found from the grid's own size, and points outside the grid have none.</summary>
    [Fact]
    public void CellUnderAPointIsFoundFromTheGrid()
    {
        Rectangle grid = MapEditorLayout.Grid(1280, 720);

        Assert.Equal((0, 0), MapEditorLayout.CellAt(grid, 32, grid.Location));
        Assert.Equal((31, 31), MapEditorLayout.CellAt(grid, 32, new Point(grid.Right - 1, grid.Bottom - 1)));
        Assert.Null(MapEditorLayout.CellAt(grid, 32, new Point(grid.X - 1, 10)));
        Assert.Null(MapEditorLayout.CellAt(grid, 32, new Point(grid.Right, 10)));
        // The middle of every cell is found as that cell.
        for (int column = 0; column < 32; column += 5)
            for (int row = 0; row < 32; row += 7)
                Assert.Equal((column, row), MapEditorLayout.CellAt(grid, 32, MapEditorLayout.Cell(grid, 32, column, row).Center));
    }

    /// <summary>The box that inserts a floor and the door options keep their parts inside them and apart.</summary>
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1440, 920)]
    public void InsertBoxAndDoorOptionsFit(int width, int height)
    {
        InsertPopupLayout insert = MapEditorLayout.InsertPopup(width, height);
        Rectangle[] parts =
        [
            insert.Title, insert.Above, insert.Below, insert.SizeTitle, insert.WidthUp, insert.WidthValue, insert.WidthDown, insert.Times,
            insert.HeightUp, insert.HeightValue, insert.HeightDown, insert.Line, insert.Add, insert.Cancel,
        ];
        Assert.True(new Rectangle(0, 0, width, height).Contains(insert.Panel));
        Assert.All(parts, part => Assert.True(insert.Panel.Contains(part)));
        for (int i = 0; i < parts.Length; i++)
            for (int j = i + 1; j < parts.Length; j++)
                Assert.False(parts[i].Intersects(parts[j]), $"part {i} overlaps part {j}");

        int left = MapEditorLayout.Grid(width, height).Right + 21;
        (Rectangle title, Rectangle rule, Rectangle body) = MapEditorLayout.RightColumn(width, height, left, 0.028f);
        Assert.True(title.Bottom < rule.Y && rule.Bottom < body.Y && body.Right <= width && body.Bottom <= height);
        Rectangle[] ticks = MapEditorLayout.EntranceBoxes(body, 21);
        Assert.All(ticks, box => Assert.True(body.Contains(box)));
        // Each box's row takes in the box and its words, and no two rows share a point.
        Rectangle[] rows = [.. ticks.Select(box => MapEditorLayout.EntranceRow(box, body.Right))];
        for (int i = 0; i < rows.Length; i++)
        {
            Assert.True(rows[i].Contains(ticks[i]) && rows[i].Right == body.Right);
            Assert.All(rows.Skip(i + 1), other => Assert.False(rows[i].Intersects(other)));
        }

        DoorOptionsLayout door = MapEditorLayout.DoorOptions(body, 22, 36, 4);
        Assert.True(body.Contains(door.Area));
        Assert.Equal(2, door.Styles.Length);
        Assert.DoesNotContain(door.Styles, row => row.Style == DungeonDoorStyle.Arched);
        Assert.All(door.Styles, row =>
        {
            Assert.Equal(4, row.Boxes.Length);
            Assert.True(body.Contains(row.Area));
            Assert.All(row.Boxes, box => Assert.True(body.Contains(box) && !row.Area.Intersects(box)));
            Assert.True(row.Boxes[(int)Facing.North].Bottom < row.Boxes[(int)Facing.West].Y);
            Assert.True(row.Boxes[(int)Facing.West].Bottom < row.Boxes[(int)Facing.South].Y);
        });
        Assert.Equal(8, door.Styles.SelectMany(row => row.Boxes).Distinct().Count());
        Assert.All(new[] { door.LeftTorch, door.RightTorch, door.Inward, door.Outward, door.Writing, door.Ink },
            field => Assert.True(door.Area.Contains(field)));
    }

    /// <summary>The floor tabs sit under the floor bar; all show while they fit, and otherwise those round the floor on the grid do.</summary>
    [Fact]
    public void FloorTabsSitUnderTheBarAndFollowTheLoadedFloor()
    {
        (Rectangle plus, _, _, _) = MapEditorLayout.FloorBar(1280, 720, 0.03f);
        Rectangle column = MapEditorLayout.LeftColumn(1280, 720);
        FloorTabsLayout few = MapEditorLayout.FloorTabs(1280, 720, 0.03f, 4, 2);

        Assert.Equal(4, few.Tabs.Length);
        Assert.Equal(Rectangle.Empty, few.Previous);
        Assert.All(few.Tabs, tab => Assert.True(tab.Y > plus.Bottom && column.Contains(tab)));
        Assert.False(few.Tabs[0].Intersects(few.Tabs[1]));

        FloorTabsLayout many = MapEditorLayout.FloorTabs(1280, 720, 0.03f, 40, 20);
        Assert.True(many.Tabs.Length < 40 && many.First <= 20 && 20 < many.First + many.Tabs.Length);
        Assert.NotEqual(Rectangle.Empty, many.Previous);
        Assert.All(many.Tabs, tab => Assert.False(tab.Intersects(many.Previous) || tab.Intersects(many.Next)));
        Assert.Equal(40 - many.Tabs.Length, MapEditorLayout.FloorTabs(1280, 720, 0.03f, 40, 39).First);
        Assert.Equal(0, MapEditorLayout.FloorTabs(1280, 720, 0.03f, 40, 0).First);
    }

    private static FloorListLayout Floors(int floors, int firstLine = 0) =>
        MapEditorLayout.FloorList(1280, 720, floors, firstLine, 0.03f, 0.01f);

    /// <summary>The floor bar is "+", a box, "-" and Save in a line, and the list is one column under it, above Close.</summary>
    [Fact]
    public void FloorBarHoldsThePlusBoxMinusAndSaveAndTheListIsUnderIt()
    {
        (Rectangle plus, Rectangle box, Rectangle minus, Rectangle save) = MapEditorLayout.FloorBar(1280, 720, 0.03f);
        Rectangle column = MapEditorLayout.LeftColumn(1280, 720);
        FloorListLayout list = Floors(5);
        int buttons = MapEditorLayout.ButtonsTop(720, 0.03f);

        Assert.True(plus.Right <= box.X && box.Right <= minus.X && minus.Right <= save.X);
        Assert.Equal(box.Size, save.Size);
        Assert.True(column.Contains(plus) && column.Contains(save));
        Assert.Equal(5, list.Rows.Length);
        Assert.All(list.Rows, row => Assert.True(row.Y >= box.Bottom && row.Bottom < buttons && list.Area.Contains(row)));
        Assert.Equal(list.Rows[0].X, list.Rows[1].X);
        Assert.False(list.Rows[0].Intersects(list.Rows[1]));
        Assert.Equal(Rectangle.Empty, list.Track);
    }

    /// <summary>When the floors do not all fit, the list scrolls to the last of them and has a scroll bar beside them.</summary>
    [Fact]
    public void FloorListScrollsWhenTheFloorsDoNotFit()
    {
        FloorListLayout top = Floors(101);
        FloorListLayout bottom = Floors(101, 1000);

        Assert.True(top.LastFirstLine > 0);
        Assert.Equal(top.LinesInView, top.Rows.Length);
        Assert.Equal(0, top.FirstFloor);
        Assert.False(top.Shows(100));
        Assert.True(bottom.Shows(100));
        Assert.Equal(top.LastFirstLine, bottom.FirstLine);
        Assert.Equal(0, Floors(101, -3).FirstLine);
        Assert.All(top.Rows, row => Assert.False(row.Intersects(top.Track)));
        Assert.True(top.Area.Contains(top.Track) && top.Track.Contains(top.Thumb) && bottom.Track.Contains(bottom.Thumb));
        Assert.Equal(top.Track.Y, top.Thumb.Y);
        Assert.InRange(bottom.Thumb.Bottom, bottom.Track.Bottom - 1, bottom.Track.Bottom);
        Assert.Equal(0, top.LineAt(top.Track.Y));
        Assert.Equal(top.LastFirstLine, top.LineAt(top.Track.Bottom));
    }

    /// <summary>The list moves only as far as it must to bring a floor into view.</summary>
    [Fact]
    public void FloorListMovesJustFarEnoughToShowAFloor()
    {
        FloorListLayout list = Floors(101, 3);

        Assert.Equal(3, list.FirstLineShowing(list.FirstFloor + 2));
        Assert.Equal(1, list.FirstLineShowing(1));
        Assert.True(Floors(101, list.FirstLineShowing(100)).Shows(100));
        Assert.Equal(4, list.FirstLineShowing(list.FirstFloor + list.Rows.Length));
    }

    /// <summary>The question box is in the window, with a button for each answer inside it.</summary>
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public void QuestionBoxHoldsItsButtons(int answers)
    {
        (Rectangle panel, Rectangle message, Rectangle[] buttons) = MapEditorLayout.Prompt(1280, 720, 0.5f, answers);

        Assert.True(new Rectangle(0, 0, 1280, 720).Contains(panel));
        Assert.True(panel.Contains(message));
        Assert.Equal(answers, buttons.Length);
        Assert.All(buttons, button => Assert.True(panel.Contains(button) && !button.Intersects(message)));
        Assert.False(buttons[0].Intersects(buttons[1]));
    }

    /// <summary>Hover text uses floor coordinates, or grid coordinates when a floor has not been loaded.</summary>
    [Fact]
    public void CellTooltipShowsCoordinatesOnly()
    {
        var editor = FloorEditor.From(FloorLibrary.Blank(1, "Floor 1", 20, 20));
        (int column, int row) = MapEditorLayout.GridCell(24, editor.Width, editor.Height, 3, 7);

        Assert.Equal("3, 7", MapEditorInfo.Coordinates(editor, 24, column, row));
        Assert.Null(MapEditorInfo.Coordinates(editor, 24, 23, 0));
        Assert.Equal("3, 4", MapEditorInfo.Coordinates(null, 24, 3, 4));
    }

    /// <summary>Only the chosen component contributes controls to the right column.</summary>
    [Fact]
    public void ComponentOptionsUseTheRightColumn()
    {
        var body = new Rectangle(1100, 70, 280, 700);
        string[] sides = ["N", "E", "S", "W"];
        PanelWidget Component(string option) => new(PanelWidgetKind.Icon, option, "", new Rectangle(20, 100, 28, 28));

        List<PanelWidget> chest = MapEditorLayout.ComponentOptions(Component(FloorOptions.Chest), body, 28, sides);
        Assert.Equal(FloorOptions.Chest, Assert.Single(chest).Option);

        List<PanelWidget> combat = MapEditorLayout.ComponentOptions(Component(FloorOptions.Combat), body, 28, sides);
        Assert.Equal(new[] { PanelWidgetKind.Icon, PanelWidgetKind.Choice }, combat.Select(widget => widget.Kind));
        Assert.All(combat, widget => Assert.True(body.Contains(widget.Area)));

        var hidden = Component("") with { Compass = FloorOptions.HiddenDoor };
        List<PanelWidget> compass = MapEditorLayout.ComponentOptions(hidden, body, 28, sides);
        Assert.Equal(Enum.GetValues<Facing>().Select(side => FloorOptions.ForSide(FloorOptions.HiddenDoor, side)),
            compass.Select(widget => widget.Option));
        Assert.All(compass, widget => Assert.True(body.Contains(widget.Area)));
        Assert.Empty(MapEditorLayout.ComponentOptions(hidden with { Compass = FloorOptions.VisibleDoor }, body, 28, sides));
    }

    /// <summary>The options for a cell fit the area given them, do not overlap, and give each text box a tick box of its own.</summary>
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1440, 920)]
    public void OptionsPanelFitsItsAreaAndPairsTextBoxesWithTickBoxes(int width, int height)
    {
        using var data = new GameData(AppData);
        MapEditorSettings settings = data.Load<MapEditorSettings>("Genre/DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json");
        Rectangle area = MapEditorLayout.OptionsArea(width, height, settings.FloorRowFraction);
        (List<PanelWidget> widgets, int rowHeight) = MapEditorLayout.PanelWidgets(area, settings.CompassPerRow, IconSideAt(width, height, settings), settings.CompassBoxSide, settings.CompassBoxGap, settings.VisibleDoorIconSide);

        Assert.True(rowHeight >= 12, $"a line of the options is only {rowHeight} pixels high");
        Assert.True(area.Right < MapEditorLayout.Grid(width, height).X && area.Bottom <= height && area.Width > 150);
        Assert.All(widgets, widget => Assert.True(area.Contains(widget.Area), $"{widget.Label} {widget.Area} is outside {area}"));
        for (int i = 0; i < widgets.Count; i++)
            for (int j = i + 1; j < widgets.Count; j++)
                Assert.False(widgets[i].Area.Intersects(widgets[j].Area), $"{widgets[i].Label} overlaps {widgets[j].Label}");
        Assert.All(FloorOptions.WithText, option =>
        {
            Assert.Contains(widgets, widget => widget.Kind == PanelWidgetKind.Text && widget.Option == option);
            Assert.Contains(widgets, widget => widget.Kind is PanelWidgetKind.Check or PanelWidgetKind.Icon && widget.Option == option);
        });
        Assert.All(FloorOptions.WithChoice, option =>
        {
            Assert.Contains(widgets, widget => widget.Kind == PanelWidgetKind.Choice && widget.Option == option);
            Assert.Contains(widgets, widget => widget.Kind is PanelWidgetKind.Check or PanelWidgetKind.Icon && widget.Option == option);
        });
        // Every icon has a tooltip, and the options that are clicked on their icon have no tick box of their own.
        Assert.All(widgets.Where(widget => widget.Icon is not null), widget => Assert.True(settings.Text.Tooltips.ContainsKey(widget.Icon!.Key), widget.Icon!.Key));
        string[] clicked = [FloorOptions.Inaccessible, FloorOptions.StairsUp, FloorOptions.StairsDown, FloorOptions.Teleporter, FloorOptions.Darkness, FloorOptions.MagicSeal, FloorOptions.Pit, FloorOptions.Chute, FloorOptions.RotatorClockwise,
            FloorOptions.RotatorCounterClockwise, FloorOptions.Key, FloorOptions.Chest, FloorOptions.Combat];
        Assert.All(clicked, option =>
        {
            Assert.Single(widgets, widget => widget.Kind == PanelWidgetKind.Icon && widget.Option == option);
            Assert.DoesNotContain(widgets, widget => widget.Kind == PanelWidgetKind.Check && widget.Option == option);
        });
        // Every icon is as big as a grid cell, and every compass box has the smaller size from the settings.
        int cellSide = IconSideAt(width, height, settings);
        Assert.All(widgets.Where(widget => widget.Kind == PanelWidgetKind.Icon && widget.Compass != FloorOptions.VisibleDoor),
            widget => Assert.Equal(new Point(cellSide, cellSide), widget.Area.Size));
        // The visible two-way door is a bigger icon with no tick boxes of its own.
        Assert.Equal(new Point(48, 48), widgets.Single(widget => widget.Compass == FloorOptions.VisibleDoor).Area.Size);
        Assert.DoesNotContain(widgets, widget => widget.Option.StartsWith(FloorOptions.VisibleDoor + ":"));
        PanelWidget[] lights = [.. widgets.Where(widget => widget.Option.StartsWith(FloorOptions.LightSource + ":"))];
        Assert.Equal(4, lights.Length);
        Assert.All(lights, widget => Assert.Equal(new Point(settings.CompassBoxSide, settings.CompassBoxSide), widget.Area.Size));
        // Pit, chute and both rotators share a line.
        string[] together = [FloorOptions.Pit, FloorOptions.Chute, FloorOptions.RotatorClockwise, FloorOptions.RotatorCounterClockwise];
        Assert.Single(widgets.Where(widget => together.Contains(widget.Option)).Select(widget => widget.Area.Y).Distinct());
        // Each compass has its north box above its icon's column, south below, west left and east right.
        Assert.All([FloorOptions.HiddenDoor, FloorOptions.VisibleOneWay, FloorOptions.HiddenOneWay, FloorOptions.LightSource], kind =>
        {
            Rectangle Side(Facing side) => widgets.Single(widget => widget.Option == FloorOptions.ForSide(kind, side)).Area;
            Rectangle north = Side(Facing.North), east = Side(Facing.East), south = Side(Facing.South), west = Side(Facing.West);
            Assert.Equal(north.X, south.X);
            Assert.Equal(west.Y, east.Y);
            Assert.Equal(north.Center.X, south.Center.X);
            Rectangle icon = widgets.Single(widget => widget.Icon is not null && widget.Area.Contains(north.Center.X, west.Center.Y) && widget.Kind == PanelWidgetKind.Icon).Area;
            Assert.Equal(settings.CompassBoxGap, icon.Y - north.Bottom);
            Assert.Equal(settings.CompassBoxGap, south.Y - icon.Bottom);
            Assert.Equal(settings.CompassBoxGap, icon.X - west.Right);
            Assert.Equal(settings.CompassBoxGap, east.X - icon.Right);
            Assert.True(north.Bottom <= west.Y && west.Bottom <= south.Y && west.Right <= north.X && north.Right <= east.X);
        });
    }

    private static int IconSideAt(int width, int height, MapEditorSettings settings) =>
        MapEditorLayout.Cell(MapEditorLayout.Grid(width, height, settings.GridNumberMargin), 32, 0, 0).Width;

    /// <summary>The stairs up stand right of the hidden two-way door's block and the stairs down right of the hidden one-way door's, in its middle line.</summary>
    [Fact]
    public void StairsStandRightOfTheHiddenDoorBlocks()
    {
        using var data = new GameData(AppData);
        MapEditorSettings settings = data.Load<MapEditorSettings>("Genre/DungeonCrawler/MapEditor/DungeonCrawlerMapEditor.json");
        (List<PanelWidget> widgets, _) = MapEditorLayout.PanelWidgets(new Rectangle(0, 0, 236, 616), settings.CompassPerRow, 32, settings.CompassBoxSide, settings.CompassBoxGap, settings.VisibleDoorIconSide);
        Rectangle Of(string option) => widgets.Single(widget => widget.Option == option).Area;

        foreach ((string kind, string stairs) in new[] { (FloorOptions.HiddenDoor, FloorOptions.StairsUp), (FloorOptions.HiddenOneWay, FloorOptions.StairsDown) })
        {
            Rectangle east = Of(FloorOptions.ForSide(kind, Facing.East)), icon = Of(stairs);
            Assert.True(icon.X >= east.Right);
            Assert.InRange(icon.Center.Y - east.Center.Y, -1, 1);
        }
    }

    /// <summary>A floor written with ToJson and saved is loaded again as the same floor.</summary>
    [Fact]
    public void SavedFloorsLoadBackTheSame()
    {
        const string name = "Genre/DungeonCrawler/Dudeburg/DungeonMap/Floor01.json";
        FloorDocument floor = FloorLibrary.Blank(1, "Floor 1", 20, 20) with { Objects = [FloorObject.Of("warp", 2, 3, null, ("to", new DungeonPoint(7, 8)))] };
        string json = floor.ToJson();

        // Opening the floor in the editor and writing it back changes nothing, teleporters included.
        Assert.Equal(json, FloorEditor.From(floor).ToFile().ToJson());
        string folder = Path.Combine(Path.GetTempPath(), "TvhdSave-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(folder, "DungeonCrawler", "DungeonMap"));
        RegistryFiles.Into(folder);
        try
        {
            using var temporary = new GameData(folder);
            temporary.WriteText(name, json);
            temporary.WriteText(name, json);

            Assert.Equal(json, temporary.LoadFloor(name).ToJson());
            Assert.Empty(Directory.GetFiles(Path.Combine(folder, "DungeonCrawler", "DungeonMap"), "*.saving"));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }
}
