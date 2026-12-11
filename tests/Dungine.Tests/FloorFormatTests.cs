// 261211_code
// 261211_documentation

using Dungine.Data;
using Dungine.Rules;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests the version 2 floor format: the registry, converting the first format, and floors that mix tiles and objects.</summary>
public class FloorFormatTests
{
    private static readonly FloorRegistry Registry = FloorRegistry.Default;

    // Three cells across and one down, written in the first format: dirt, a key, and an open floor with a door between the last two.
    private const string FirstFormat = """
        {
          "floor": 2, "name": "Old", "entryMessage": "In.",
          "start": { "x": 0, "y": 0, "facing": "East", "allowExit": true },
          "width": 3, "height": 1,
          "map": [ "+#+B+#+", "#a Kd #", "+#+A+#+" ],
          "warps": [ { "from": { "x": 0, "y": 0 }, "to": { "x": 2, "y": 0 } } ],
          "hidden": [ { "x": 2, "y": 0, "side": "West" } ],
          "notes": [
            { "x": 0, "y": 0, "magicSeal": true, "torches": "NE" },
            { "x": 1, "y": 0, "message": "A key.", "keyDoor": { "x": 2, "y": 0, "side": "West" } }
          ]
        }
        """;

    // The same size in the new format, every cell and edge of its own kind and a ceiling over two of the cells.
    private const string Mixed = """
        {
          "version": 2, "floor": 1, "name": "Mixed", "entryMessage": "",
          "start": { "x": 0, "y": 0, "facing": "East" },
          "width": 3, "height": 1,
          "legend": {
            "floor": { "a": "floor.dirt.a", "c": "floor.dirt.c", "~": "floor.dark" },
            "ceiling": { "s": "ceiling.stone", ".": "ceiling.none" },
            "edges": { " ": "edge.open", "A": "wall.stone.a", "C": "wall.stone.c", "o": "door.oak", "#": "wall.plain" }
          },
          "layers": {
            "floor": [ "ac~" ],
            "ceiling": [ "ss." ],
            "edges": [ "+A+C+#+", "A o   C", "+#+C+A+" ]
          },
          "objects": [
            { "id": "torch", "x": 0, "y": 0, "side": "N" },
            { "id": "torch", "x": 0, "y": 0, "side": "E" },
            { "id": "sign", "x": 0, "y": 0, "side": "N", "text": "Mind the dark." },
            { "id": "message", "x": 0, "y": 0, "text": "Hello." },
            { "id": "combat", "x": 2, "y": 0, "mob": "Rats" }
          ]
        }
        """;

    /// <summary>A door's details are saved and read back on the face that was edited.</summary>
    [Fact]
    public void DoorDetailsRoundTripOnTheEditedFace()
    {
        FloorEditor editor = FloorEditor.From(FloorLibrary.Blank(1, "Test", 4, 4));
        var face = new DungeonEdgeMark(1, 1, Facing.East);
        var reverse = new DungeonEdgeMark(2, 1, Facing.West);
        Assert.True(editor.Toggle(FloorOptions.ForSide(FloorOptions.VisibleDoor, face.Side), face.X, face.Y, DungeonDoorStyle.Oak));
        editor.SetDoorDetails(face, new DoorDetails(true, false, "KEEP OUT", "ab12cd"));
        var expected = new DoorDetails(true, false, "KEEP OUT", "#AB12CD");
        Assert.Equal(expected, editor.DetailsAt(face));
        Assert.Equal(new DoorDetails(), editor.DetailsAt(reverse));
        editor.SetDoorDetails(face, expected with { Ink = "#Z00000" });
        Assert.Equal(expected, editor.DetailsAt(face));

        FloorDocument saved = Read(editor.ToFile().ToJson());
        DungeonFloor floor = saved.Validate("Saved.json");
        Assert.Equal(expected, floor.DetailsAt(face));
        Assert.Null(floor.DetailsAt(reverse));
        Assert.True(floor.LightAt(1.5f, 1.5f) > 0);
        Assert.True(editor.Toggle(FloorOptions.ForSide(FloorOptions.VisibleDoor, reverse.Side), reverse.X, reverse.Y));
        Assert.Null(editor.ToFile().Validate("Removed.json").DetailsAt(face));
    }

    private static FloorDocument Read(string json, string file = "Test.json") => FloorDocument.Parse(json, file, Registry);

    /// <summary>The registry lists tiles and object types with stable ids, and says what each tile does.</summary>
    [Fact]
    public void TheRegistryNamesEveryTileAndObject()
    {
        Assert.Equal(DungeonCell.Rock, Registry.Tile("floor.rock").Cell);
        Assert.Equal(DungeonCell.DownStairs, Registry.Tile("floor.stairs.down").Cell);
        Assert.Equal(DungeonEdge.OneWayEast, Registry.Tile("door.oneway.east").Edge);
        Assert.Equal(DungeonDoorStyle.Steel, Registry.Tile("door.steel").Door);
        Assert.Equal("DirtFloor_C", Registry.Tile("floor.dirt.c").Texture);
        Assert.Equal(2, Registry.Tile("wall.stone.c").Style);
        Assert.Equal(FloorLayer.Ceiling, Registry.Tile("ceiling.stone").Layer);
        Assert.All(Enum.GetValues<DungeonCell>(), kind => Assert.Equal(kind, Registry.CellTile(kind).Cell));
        Assert.All(new[] { "torch", "sign", "combat", "message", "comment", "magicSeal", "rotator", "specialEvent", "key", "warp", "hiddenDoor" },
            id => Assert.NotNull(Registry.FindObject(id)));
        Assert.Equal(FloorPlacement.Side, Registry.FindObject("sign")!.Entry.Placement);
        Assert.Equal(FloorPropType.Edge, Registry.FindObject("key")!.Entry.Props!["opens"].Type);
    }

    /// <summary>A floor in the first format is converted when read: its map becomes grids with legends, and its notes, warps and hidden doors become objects.</summary>
    [Fact]
    public void TheFirstFormatIsConvertedToVersion2()
    {
        FloorDocument floor = Read(FirstFormat);
        DungeonFloor built = floor.Validate("Old.json");

        Assert.Equal("floor.key", floor.CellTileId(1, 0));
        Assert.Equal("floor.dirt.a", floor.CellTileId(0, 0));
        Assert.Equal("floor.plain", floor.CellTileId(2, 0));
        Assert.Equal("door.arched", floor.EdgeTileId(1, 4));
        Assert.Equal("wall.stone.b", floor.EdgeTileId(0, 3));
        Assert.Null(floor.Layers.Ceiling);
        Assert.Equal(
            [
                FloorObject.Of("torch", 0, 0, Facing.North), FloorObject.Of("torch", 0, 0, Facing.East), FloorObject.Of("magicSeal", 0, 0),
                FloorObject.Of("warp", 0, 0, null, ("to", new DungeonPoint(2, 0))),
                FloorObject.Of("message", 1, 0, null, ("text", "A key.")),
                FloorObject.Of("key", 1, 0, null, ("opens", new DungeonEdgeMark(2, 0, Facing.West))),
                FloorObject.Of("hiddenDoor", 2, 0, Facing.West),
            ],
            floor.Objects);

        // The floor plays as it did: the same cells, torches, key, warp and message.
        Assert.Equal(0, built.FloorStyleAt(0, 0));
        Assert.Equal(-1, built.FloorStyleAt(2, 0));
        Assert.Equal(DungeonCell.Key, built.CellAt(1, 0));
        Assert.True(built.HasTorch(0, 0, Facing.North) && built.HasTorch(0, 0, Facing.East) && !built.HasTorch(0, 0, Facing.South));
        Assert.Equal(new DungeonPoint(2, 0), built.WarpFrom(0, 0));
        Assert.True(built.KeyOpens(new DungeonPoint(1, 0), 2, 0, Facing.West));
        Assert.Equal("A key.", built.MessageAt(1, 0));
        Assert.True(built.OffersExit(0, 0));
        Assert.Equal(1, built.WallStyleAt(1, 0, Facing.North));
    }

    /// <summary>A converted floor is written as version 2, and that text reads back as the same floor, whichever way it is read.</summary>
    [Fact]
    public void ConvertedFloorsAreSavedAsVersion2()
    {
        FloorDocument floor = Read(FirstFormat);
        string json = floor.ToJson();

        Assert.StartsWith("{\n  \"version\": 2,", json);
        Assert.DoesNotContain("\"map\"", json);
        Assert.Equal(json, Read(json).ToJson());
        Assert.Equal(json, FloorEditor.From(floor).ToFile().ToJson());
        // One row, one object, one legend per line.
        Assert.Contains("      \"ac~\"", Read(Mixed).ToJson());
        Assert.Contains("    { \"id\": \"key\", \"x\": 1, \"y\": 0, \"opens\": { \"x\": 2, \"y\": 0, \"side\": \"W\" } },", json);
    }

    /// <summary>Every cell can have its own floor, ceiling and walls, and any number of objects.</summary>
    [Fact]
    public void CellsMixFloorsCeilingsAndWalls()
    {
        DungeonFloor floor = Read(Mixed).Validate("Mixed.json");

        Assert.Equal(["floor.dirt.a", "floor.dirt.c", "floor.dark"], [floor.FloorIdAt(0, 0)!, floor.FloorIdAt(1, 0)!, floor.FloorIdAt(2, 0)!]);
        Assert.Equal(["ceiling.stone", "ceiling.stone", "ceiling.none"], [floor.CeilingIdAt(0, 0)!, floor.CeilingIdAt(1, 0)!, floor.CeilingIdAt(2, 0)!]);
        Assert.Equal([0, 2, -1], [floor.FloorStyleAt(0, 0), floor.FloorStyleAt(1, 0), floor.FloorStyleAt(2, 0)]);
        Assert.True(floor.IsDark(2, 0));
        Assert.Equal([0, 2, 0], [floor.WallStyleAt(0, 0, Facing.North), floor.WallStyleAt(1, 0, Facing.North), floor.WallStyleAt(2, 0, Facing.North)]);
        Assert.Equal([2, 2, 0], [floor.WallStyleAt(2, 0, Facing.East), floor.WallStyleAt(1, 0, Facing.South), floor.WallStyleAt(0, 0, Facing.South)]);
        Assert.Equal(DungeonEdge.Door, floor.EdgeToward(0, 0, Facing.East));
        Assert.Equal(DungeonDoorStyle.Oak, floor.DoorStyleAt(1, 0, Facing.West));
        Assert.Equal(DungeonEdge.Open, floor.EdgeToward(1, 0, Facing.East));

        Assert.Equal(["torch", "torch", "sign", "message"], floor.ObjectsAt(0, 0).Select(item => item.Id));
        Assert.Equal("Mind the dark.", floor.ObjectsAt(0, 0).Single(item => item.Id == "sign").Get<string>("text"));
        Assert.Equal("Rats", floor.CombatAt(2, 0));
        Assert.Empty(floor.ObjectsAt(1, 0));
        Assert.Equal(5, floor.Objects.Count);
    }

    /// <summary>The editor keeps a floor's ceiling layer and its legends, and changing a cell adds only what it needs to the legend.</summary>
    [Fact]
    public void TheEditorKeepsCeilingsAndMixedTiles()
    {
        FloorEditor editor = FloorEditor.From(Read(Mixed));

        Assert.Equal(DungeonCell.DarkFloor, editor.CellAt(2, 0));
        Assert.True(editor.Toggle("pit", 1, 0));
        FloorDocument saved = editor.ToFile();

        Assert.Equal("floor.pit", saved.CellTileId(1, 0));
        Assert.Equal("floor.dirt.a", saved.CellTileId(0, 0));
        Assert.Equal(["ss."], saved.Layers.Ceiling!);
        Assert.Equal("wall.stone.c", saved.EdgeTileId(0, 3));
        saved.Validate("Saved.json");
        Assert.Contains("\"ceiling\": [", saved.ToJson());
    }

    /// <summary>A floor file that names a tile, an object or a setting the registry or format does not have is refused, naming the file.</summary>
    [Fact]
    public void FilesThatTheRegistryDoesNotKnowAreRefused()
    {
        void Refused(string json, string reason) =>
            Assert.Contains(reason, Assert.Throws<InvalidDataException>(() => Read(json, "Bad.json").Validate("Bad.json")).Message);
        string Edit(string from, string to) => Mixed.Replace(from, to);

        Refused(Edit("floor.dark", "floor.lava"), "Bad.json");
        Refused(Edit("floor.dark", "floor.lava"), "\"floor.lava\", which is not a floor tile");
        Refused(Edit("floor.dark", "wall.plain"), "which is not a floor tile");
        Refused(Edit("\"id\": \"combat\"", "\"id\": \"dragon\""), "not in the registry");
        Refused(Edit("\"mob\": \"Rats\"", "\"mob\": 5"), "\"mob\" of the object \"combat\" must be text");
        Refused(Edit("\"mob\": \"Rats\"", "\"mob\": \"Rats\", \"hp\": 5"), "which its type does not have");
        Refused(Edit("\"text\": \"Hello.\"", "\"txt\": \"Hello.\""), "which its type does not have");
        Refused(Edit("\"version\": 2", "\"version\": 3"), "version");
        Refused(Edit("\"width\": 3", "\"wide\": 3"), "wide");
        Refused(Edit("\"ss.\"", "\"sx.\""), "ceiling row 0, character 1 holds 'x'");
        Refused(Edit("\"A o   C\"", "\"A o  C\""), "edges row 1");
        Refused(Edit("\"+A+C+#+\"", "\"+A+C+ +\""), "outer edge open");
    }

    /// <summary>The shipped Floor01 is a version 2 file, loads, and is written back byte for byte as it is.</summary>
    [Fact]
    public void TheShippedFloorIsVersion2()
    {
        const string file = "Genre/DungeonCrawler/Dudeburg/DungeonMap/Floor01.json";
        using var data = new GameData(TestAppData.Root);
        string text = File.ReadAllText(data.AssetPath(file));

        Assert.Contains("\"version\": 2", text);
        DungeonFloor floor = data.LoadDungeonFloor(file, DungeonLimits.Load(data));
        Assert.Equal((32, 32), (floor.Width, floor.Height));
        Assert.Equal(text, data.LoadFloor(file).ToJson());
        Assert.Equal(text, FloorEditor.From(data.LoadFloor(file), data.FloorRegistry).ToFile().ToJson());
    }
}
