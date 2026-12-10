// 261210_code
// 261208_documentation

using Dungine.Data;
using Dungine.Rules;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests the floor list's files: listing, a blank floor, inserting below a floor and removing one.</summary>
public class FloorLibraryTests
{
    private const string Folder = "Floors";

    // A temporary AppData with two blank floors.
    private static (string Root, GameData Data) TwoFloors()
    {
        string root = RegistryFiles.Into(Directory.CreateTempSubdirectory().FullName);
        string folder = Directory.CreateDirectory(Path.Combine(root, Folder)).FullName;
        foreach (int number in new[] { 1, 2 })
            File.WriteAllText(Path.Combine(folder, FloorLibrary.FileName(number)), FloorLibrary.Blank(number, FloorLibrary.DefaultName(number), 20, 20).ToJson());

        return (root, new GameData(root));
    }

    /// <summary>A blank floor is valid, open inside a wall, and writes and loads back as itself.</summary>
    [Fact]
    public void BlankFloorIsValidAndRoundTrips()
    {
        FloorDocument blank = FloorLibrary.Blank(3, "Floor 3", 20, 20);
        blank.Validate("blank");
        FloorEditor floor = FloorEditor.From(blank);
        string root = RegistryFiles.Into(Directory.CreateTempSubdirectory().FullName);
        try
        {
            File.WriteAllText(Path.Combine(root, "b.json"), blank.ToJson());
            using var data = new GameData(root);

            Assert.Equal(blank.ToJson(), data.LoadFloor("b.json").ToJson());
            Assert.Equal(blank.ToJson(), FloorEditor.From(blank).ToFile().ToJson());
            Assert.Equal((20, 20), (blank.Width, blank.Height));
            string[] ceiling = Assert.IsType<string[]>(blank.Layers.Ceiling);
            Assert.Equal(20, ceiling.Length);
            Assert.All(ceiling, row => Assert.Equal(20, row.Length));
            Assert.All(ceiling.SelectMany(row => row), glyph => Assert.StartsWith("ceiling.rock.", blank.Legend.Ceiling[glyph]));
            Assert.Equal(DungeonCell.Floor, floor.CellAt(0, 0));
            Assert.Equal(DungeonEdge.Wall, floor.EdgeAt(0, 0, Facing.North));
            Assert.Equal(DungeonEdge.Wall, floor.EdgeAt(19, 19, Facing.East));
            Assert.Equal(DungeonEdge.Open, floor.EdgeAt(5, 5, Facing.North));
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>A missing floor 1 is made blank at the size asked for, with its folder; a floor that is there, or any other floor, is left alone.</summary>
    [Fact]
    public void AMissingFirstFloorIsMadeAndAnExistingOneIsKept()
    {
        string root = RegistryFiles.Into(Directory.CreateTempSubdirectory().FullName);
        try
        {
            using var data = new GameData(root);
            var blank = new BlankFloorSettings("Floor 1", 24, 24);

            FloorLibrary.EnsureFirst(data, "Floors/Floor02.json", blank);
            Assert.False(Directory.Exists(Path.Combine(root, Folder)));

            FloorLibrary.EnsureFirst(data, "Floors/Floor01.json", blank);
            FloorDocument made = data.LoadFloor("Floors/Floor01.json");
            DungeonFloor floor = made.Validate("Floor01.json");
            Assert.Equal((1, "Floor 1", 24, 24), (floor.Number, floor.Name, floor.Width, floor.Height));
            for (int y = 0; y < floor.Height; y++)
            {
                for (int x = 0; x < floor.Width; x++)
                {
                    Assert.Equal(DungeonCell.Floor, floor.CellAt(x, y));
                    // Open everywhere but the outer edge, which a floor must close.
                    Assert.Equal(y == 0 ? DungeonEdge.Wall : DungeonEdge.Open, floor.EdgeToward(x, y, Facing.North));
                    Assert.Equal(x == 0 ? DungeonEdge.Wall : DungeonEdge.Open, floor.EdgeToward(x, y, Facing.West));
                }
            }

            FloorLibrary.EnsureFirst(data, "Floors/Floor01.json", new BlankFloorSettings("Other", 4, 4));
            Assert.Equal(made.ToJson(), data.LoadFloor("Floors/Floor01.json").ToJson());
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>The list is in order of floor number, with the names from the files.</summary>
    [Fact]
    public void ListIsInOrderOfNumber()
    {
        (string root, GameData data) = TwoFloors();
        try
        {
            using (data)
            {
                List<FloorEntry> floors = FloorLibrary.List(data, Folder);

                Assert.Equal([1, 2], floors.Select(floor => floor.Number));
                Assert.Equal(["Floors/Floor01.json", "Floors/Floor02.json"], floors.Select(floor => floor.File));
                Assert.Equal("Floor 2", floors[1].Name);
            }
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>Inserting below floor 1 makes a blank floor 2 and moves the old floor 2 to 3, with its default name following; removing it puts everything back.</summary>
    [Fact]
    public void InsertingAndRemovingRenumbersTheFloorsAfter()
    {
        (string root, GameData data) = TwoFloors();
        try
        {
            using (data)
            {
                string first = File.ReadAllText(Path.Combine(root, Folder, "Floor01.json"));
                string second = File.ReadAllText(Path.Combine(root, Folder, "Floor02.json"));

                FloorEntry added = FloorLibrary.Insert(data, Folder, 1, 32, 32, new DungeonLimits(32, 99));

                Assert.Equal(2, added.Number);
                Assert.Equal(first, File.ReadAllText(Path.Combine(root, Folder, "Floor01.json")));
                FloorDocument inserted = data.LoadFloor("Floors/Floor02.json");
                Assert.DoesNotContain(FloorDocument.EdgeCharacters(inserted.Layers.Edges), edge => inserted.Legend.Edges[edge] == "wall.plain");
                Assert.Equal(inserted.ToJson(), inserted.WithWallStyles().ToJson());
                Assert.Equal(Unstyled(FloorLibrary.Blank(2, "Floor 2", 32, 32)), Unstyled(inserted));
                FloorDocument moved = data.LoadFloor("Floors/Floor03.json");
                Assert.Equal((3, "Floor 3"), (moved.Floor, moved.Name));
                Assert.Equal(second.Replace("\"floor\": 2", "\"floor\": 3").Replace("Floor 2", "Floor 3"), File.ReadAllText(Path.Combine(root, Folder, "Floor03.json")));
                Assert.Equal(3, FloorLibrary.List(data, Folder).Count);

                FloorLibrary.Remove(data, Folder, 2);

                Assert.Equal(2, Directory.GetFiles(Path.Combine(root, Folder), "*.json").Length);
                Assert.Equal(first, File.ReadAllText(Path.Combine(root, Folder, "Floor01.json")));
                Assert.Equal(second, File.ReadAllText(Path.Combine(root, Folder, "Floor02.json")));
                Assert.Empty(Directory.GetFiles(Path.Combine(root, Folder), "*.saving"));
            }
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>Inserting below the last floor adds one at the end, and removing a floor that is not there is refused.</summary>
    [Fact]
    public void InsertAtTheEndAndRemoveMissingFloor()
    {
        (string root, GameData data) = TwoFloors();
        try
        {
            using (data)
            {
                Assert.Equal("Floors/Floor03.json", FloorLibrary.Insert(data, Folder, 2, 32, 32, new DungeonLimits(32, 99)).File);
                Assert.Throws<InvalidDataException>(() => FloorLibrary.Remove(data, Folder, 9));
                Assert.Equal(3, FloorLibrary.List(data, Folder).Count);
            }
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>A floor can be inserted above the first, at the size asked for, and a size past the most is refused.</summary>
    [Fact]
    public void InsertingAboveTheFirstFloorAtAChosenSize()
    {
        (string root, GameData data) = TwoFloors();
        try
        {
            using (data)
            {
                var limits = new DungeonLimits(32, 99);

                FloorEntry added = FloorLibrary.Insert(data, Folder, 0, 12, 5, limits);

                Assert.Equal(1, added.Number);
                FloorDocument floor = data.LoadFloor(added.File);
                Assert.Equal((12, 5), (floor.Width, floor.Height));
                floor.Validate(added.File, limits);
                Assert.Equal([1, 2, 3], FloorLibrary.List(data, Folder).Select(entry => entry.Number));
                Assert.Throws<InvalidDataException>(() => FloorLibrary.Insert(data, Folder, 0, 33, 5, limits));
                Assert.Throws<InvalidDataException>(() => FloorLibrary.Insert(data, Folder, 0, 5, 0, limits));
                Assert.Equal(3, FloorLibrary.List(data, Folder).Count);
            }
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>No floor is inserted once the highest number is taken, and a floor numbered past it is refused.</summary>
    [Fact]
    public void FloorsStopAtTheHighestNumber()
    {
        (string root, GameData data) = TwoFloors();
        try
        {
            using (data)
            {
                var limits = new DungeonLimits(32, 2);

                Assert.False(FloorLibrary.HasRoom(FloorLibrary.List(data, Folder), 2));
                Assert.True(FloorLibrary.HasRoom(FloorLibrary.List(data, Folder), 3));
                Assert.Throws<InvalidDataException>(() => FloorLibrary.Insert(data, Folder, 1, 32, 32, limits));
                Assert.Equal([1, 2], FloorLibrary.List(data, Folder).Select(floor => floor.Number));
                Assert.Throws<InvalidDataException>(() => FloorLibrary.Blank(3, "Floor 3", 4, 4).Validate("Floor03.json", limits));
                using var shipped = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
                Assert.Equal(99, DungeonLimits.Load(shipped).MaxFloorNumber);
            }
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    /// <summary>The floor that was on the grid keeps its place: its number moves with an insert or a remove, or is gone.</summary>
    [Theory]
    [InlineData(1, 1, 1)]
    [InlineData(2, 1, 3)]
    [InlineData(5, 1, 6)]
    public void NumberAfterInsert(int number, int after, int expected) => Assert.Equal(expected, FloorLibrary.AfterInsert(number, after));

    /// <summary>The floor that was on the grid keeps its place when a floor is removed, unless it is the one removed.</summary>
    [Fact]
    public void NumberAfterRemove()
    {
        Assert.Equal(1, FloorLibrary.AfterRemove(1, 2));
        Assert.Null(FloorLibrary.AfterRemove(2, 2));
        Assert.Equal(2, FloorLibrary.AfterRemove(3, 2));
    }

    // A floor's cells and edges by id, with every dirt floor as plain floor and every styled wall as plain wall.
    private static string[] Unstyled(FloorDocument floor) =>
    [
        .. Enumerable.Range(0, floor.Height).Select(y => string.Join(' ', Enumerable.Range(0, floor.Width).Select(x => floor.CellTileId(x, y).StartsWith("floor.dirt.") ? FloorRegistry.PlainFloorId : floor.CellTileId(x, y)))),
        .. Enumerable.Range(0, floor.Layers.Edges.Length).Select(row => string.Join(' ', Enumerable.Range(0, floor.Layers.Edges[row].Length)
            .Where(column => (row + column) % 2 == 1).Select(column => floor.EdgeTileId(row, column).StartsWith("wall.stone.") ? FloorRegistry.PlainWallId : floor.EdgeTileId(row, column)))),
    ];
}
