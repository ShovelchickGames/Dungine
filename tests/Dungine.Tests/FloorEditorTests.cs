// 261211_code
// 261211_documentation

using System.Text.Json;
using System.Text.Json.Serialization;
using Dungine.Data;
using Dungine.Rules;
using Dungine.Scenes;
using Microsoft.Xna.Framework;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests changing the options of a dungeon floor's cells and writing the floor back.</summary>
public class FloorEditorTests
{
    // Three cells across and two down, every edge between them open, the party starting at the top left.
    private static FloorEditor Open() => FloorEditor.From(new LegacyFloorFile(
        1, "Test", "In.", new DungeonStart(0, 0, Facing.North), 3, 2,
        ["+#+#+#+", "#     #", "+ + + +", "#     #", "+#+#+#+"]).ToDocument());

    /// <summary>Door art is stored on the shared edge and reaches the first-person view after a JSON round trip.</summary>
    [Theory]
    [InlineData('o')]
    [InlineData('s')]
    public void DoorStyleRoundTripsAndKeepsTheLock(char character)
    {
        FloorEditor editor = Open();
        DungeonDoorStyle style = (DungeonDoorStyle)character;
        var tool = new EditorTool(FloorOptions.VisibleDoor, true, "S");
        Assert.Equal(ToolResult.Done, tool.Apply(editor, 0, 0, style));
        Assert.True(editor.Toggle(FloorOptions.Key, 1, 0));
        Assert.True(editor.LinkKey(1, 0, 0, 0, Facing.South));

        editor.SetDoorStyle(0, 1, Facing.North, DungeonDoorStyle.Arched);
        Assert.Equal("door.arched", editor.ToFile().EdgeTileId(2, 1));
        editor.SetDoorStyle(0, 0, Facing.South, style);
        Assert.Equal(character == 'o' ? "door.oak" : "door.steel", editor.ToFile().EdgeTileId(2, 1));

        DungeonFloor floor = FloorDocument.Parse(editor.ToFile().ToJson(), "test.json", FloorRegistry.Default).Validate("test.json");
        Assert.Equal(DungeonEdge.Door, floor.EdgeToward(0, 0, Facing.South));
        Assert.Equal(style, floor.DoorStyleAt(0, 1, Facing.North));
        Assert.False(floor.CanStep(0, 0, Facing.South));
        Assert.True(floor.CanStep(0, 0, Facing.South, new HashSet<DungeonPoint> { new(1, 0) }));

        var view = new Rectangle(0, 0, 400, 300);
        Assert.Contains(DungeonViewGeometry.Build(floor, new DungeonPosition(0, 0, Facing.South), view, 3, 0.35f),
            face => face.Kind == DungeonFaceKind.Door && face.DoorStyle == style);
        Assert.Contains(DungeonViewGeometry.Build(floor, new DungeonPosition(0, 0, Facing.East), view, 3, 0.35f),
            face => face.Kind == DungeonFaceKind.SideDoor && face.DoorStyle == style);
    }

    /// <summary>A chest is placed and removed with a click, is written as a chest tile and loads back.</summary>
    [Fact]
    public void AChestIsToggledAndSavedAsAChestTile()
    {
        FloorEditor editor = Open();

        Assert.True(editor.Toggle(FloorOptions.Chest, 1, 0));
        Assert.True(editor.IsOn(FloorOptions.Chest, 1, 0));
        Assert.Equal(DungeonCell.Chest, editor.CellAt(1, 0));
        FloorDocument file = editor.ToFile();
        Assert.Equal("floor.chest", file.CellTileId(1, 0));
        Assert.Equal(DungeonCell.Chest, FloorEditor.From(file).CellAt(1, 0));

        Assert.True(editor.Toggle(FloorOptions.Chest, 1, 0));
        Assert.Equal(DungeonCell.Floor, editor.CellAt(1, 0));
    }

    /// <summary>A door set on one side of a cell is on the neighbour's facing side too, and turning it off leaves a wall.</summary>
    [Fact]
    public void DoorsAreSharedByBothCellsAndTurnBackIntoWalls()
    {
        FloorEditor editor = Open();

        Assert.True(editor.Toggle(FloorOptions.ForSide(FloorOptions.VisibleDoor, Facing.East), 0, 0));
        Assert.Equal(DungeonEdge.Door, editor.EdgeAt(0, 0, Facing.East));
        Assert.Equal(DungeonEdge.Door, editor.EdgeAt(1, 0, Facing.West));
        Assert.True(editor.IsOn("door:W", 1, 0));
        Assert.False(editor.IsOn("hdoor:E", 0, 0));

        Assert.True(editor.Toggle("door:E", 0, 0));
        Assert.Equal(DungeonEdge.Wall, editor.EdgeAt(1, 0, Facing.West));
    }

    /// <summary>A hidden door is a door that is listed as hidden once, whichever of its two cells set it, and switching kinds replaces the old one.</summary>
    [Fact]
    public void HiddenDoorsAreListedOnce()
    {
        FloorEditor editor = Open();

        Assert.True(editor.Toggle("hdoor:S", 1, 0));
        Assert.True(editor.IsHidden(1, 1, Facing.North));
        Assert.Equal(FloorObject.Of("hiddenDoor", 1, 1, Facing.North), Assert.Single(editor.ToFile().Objects));
        editor.ToFile().Validate("test.json");

        Assert.True(editor.Toggle("door:N", 1, 1));
        Assert.False(editor.IsHidden(1, 0, Facing.South));
        Assert.Empty(editor.ToFile().Objects);
        Assert.True(editor.Toggle("hdoor:E", 0, 1));
        Assert.True(editor.Toggle("honeway:E", 0, 1));
        Assert.Equal(DungeonEdge.OneWayEast, editor.EdgeAt(0, 1, Facing.East));
        Assert.Single(editor.ToFile().Objects);
    }

    /// <summary>A one-way door opens the way of the side it was set on, and the other cell does not show it as its own.</summary>
    [Fact]
    public void OneWayDoorsOpenTheWayOfTheirSide()
    {
        FloorEditor editor = Open();

        Assert.True(editor.Toggle("oneway:N", 1, 1));
        Assert.Equal(DungeonEdge.OneWayNorth, editor.EdgeAt(1, 1, Facing.North));
        Assert.Equal(DungeonEdge.OneWayNorth, editor.EdgeAt(1, 0, Facing.South));
        Assert.False(editor.IsOn("oneway:S", 1, 0));
        Assert.True(editor.ToFile().Validate("test.json").CanStep(1, 1, Facing.North));
    }

    /// <summary>Rock gets four walls and loses its notes; nothing joins it with a door, and the party's start cannot become rock.</summary>
    [Fact]
    public void InaccessibleCellsAreWalledAndRefuseDoors()
    {
        FloorEditor editor = Open();
        Assert.True(editor.Toggle("door:E", 1, 0));
        Assert.True(editor.Toggle("seal", 2, 0));

        Assert.True(editor.Toggle("rock", 2, 0));
        Assert.Equal(DungeonCell.Rock, editor.CellAt(2, 0));
        Assert.All(Enum.GetValues<Facing>(), side => Assert.Equal(DungeonEdge.Wall, editor.EdgeAt(2, 0, side)));
        Assert.Null(editor.MarksAt(2, 0));
        Assert.False(editor.Toggle("door:E", 1, 0));
        Assert.False(editor.Toggle("seal", 2, 0));
        Assert.False(editor.Toggle("rock", 0, 0));
        editor.ToFile().Validate("test.json");

        Assert.True(editor.Toggle("rock", 2, 0));
        Assert.Equal(DungeonCell.Floor, editor.CellAt(2, 0));
        Assert.False(editor.Toggle("pit", 5, 5));
    }

    /// <summary>A cell is one kind at a time; a turn table keeps its direction and a key its name, and both are dropped with the kind.</summary>
    [Fact]
    public void CellKindsReplaceEachOther()
    {
        FloorEditor editor = Open();

        Assert.True(editor.Toggle("pit", 1, 0));
        Assert.True(editor.Toggle("stairs:up", 1, 0));
        Assert.Equal(DungeonCell.UpStairs, editor.CellAt(1, 0));
        Assert.False(editor.IsOn("pit", 1, 0));

        Assert.True(editor.Toggle("rot:cw", 1, 1));
        Assert.True(editor.IsOn("rot:cw", 1, 1));
        Assert.True(editor.Toggle("rot:ccw", 1, 1));
        Assert.False(editor.IsOn("rot:cw", 1, 1));
        Assert.Equal(FloorObject.Of("rotator", 1, 1, null, ("direction", "CCW")), Assert.Single(editor.ToFile().Objects));
        Assert.True(editor.Toggle("rot:ccw", 1, 1));
        Assert.Equal(DungeonCell.Floor, editor.CellAt(1, 1));
        Assert.Empty(editor.ToFile().Objects);

        Assert.True(editor.Toggle("key", 2, 1));
        Assert.Equal(DungeonCell.Key, editor.CellAt(2, 1));
        Assert.Empty(editor.ToFile().Objects);
        Assert.True(editor.Toggle("pit", 2, 1));
        Assert.Empty(editor.ToFile().Objects);
    }

    /// <summary>Light-source sides can be ticked together, are saved as letters in the order N, E, S, W and read back.</summary>
    [Fact]
    public void LightSourceSidesAreTickedTogetherAndSaved()
    {
        FloorEditor editor = Open();

        Assert.True(editor.Toggle("light:W", 1, 0));
        Assert.True(editor.Toggle("light:N", 1, 0));
        Assert.True(editor.IsOn("light:N", 1, 0));
        Assert.True(editor.IsOn("light:W", 1, 0));
        Assert.False(editor.IsOn("light:E", 1, 0));
        Assert.False(editor.IsOn("light:N", 0, 0));
        Assert.Equal([FloorObject.Of("torch", 1, 0, Facing.North), FloorObject.Of("torch", 1, 0, Facing.West)], editor.ToFile().Objects);
        Assert.Contains("{ \"id\": \"torch\", \"x\": 1, \"y\": 0, \"side\": \"N\" }", editor.ToFile().ToJson());

        FloorEditor again = FloorEditor.From(editor.ToFile());
        Assert.True(again.IsOn("light:N", 1, 0) && again.IsOn("light:W", 1, 0));

        Assert.True(editor.Toggle("light:N", 1, 0));
        Assert.True(editor.Toggle("light:W", 1, 0));
        Assert.Empty(editor.ToFile().Objects);
        Assert.Equal(Facing.South, FloorOptions.TorchSide("light:S"));
        Assert.Null(FloorOptions.TorchSide("light:X"));
        Assert.Null(FloorOptions.TorchSide("door:N"));
    }

    /// <summary>Message, comment and combat each have a text that is saved while the option is on, and nothing once it is off.</summary>
    [Fact]
    public void TextOptionsKeepTheirTextOnlyWhileOn()
    {
        FloorEditor editor = Open();

        editor.SetText("message", 1, 0, "ignored: not on yet");
        Assert.Equal("", editor.TextOf("message", 1, 0));
        Assert.True(editor.Toggle("message", 1, 0));
        editor.SetText("message", 1, 0, "A cold draught.");
        Assert.True(editor.Toggle("combat", 1, 0));
        editor.SetText("combat", 1, 0, "Rats");
        Assert.True(editor.Toggle("comment", 1, 0));
        Assert.True(editor.Toggle("event", 1, 0));
        Assert.Equal(
            [
                FloorObject.Of("message", 1, 0, null, ("text", "A cold draught.")), FloorObject.Of("comment", 1, 0, null, ("text", "")),
                FloorObject.Of("combat", 1, 0, null, ("mob", "Rats")), FloorObject.Of("specialEvent", 1, 0),
            ],
            editor.ToFile().Objects);

        Assert.True(editor.Toggle("message", 1, 0));
        Assert.True(editor.Toggle("combat", 1, 0));
        Assert.True(editor.Toggle("comment", 1, 0));
        Assert.True(editor.Toggle("event", 1, 0));
        Assert.Empty(editor.ToFile().Objects);
    }

    /// <summary>A combat starts on Random, can be changed to a mob, and is written with what was picked.</summary>
    [Fact]
    public void ACombatStartsOnRandomAndKeepsTheMobPicked()
    {
        FloorEditor editor = Open();

        editor.SetText("combat", 1, 0, "Bats");
        Assert.Equal("", editor.TextOf("combat", 1, 0));
        Assert.True(editor.Toggle("combat", 1, 0));
        Assert.Equal(FloorOptions.RandomMob, editor.TextOf("combat", 1, 0));
        Assert.Equal(FloorOptions.RandomMob, Assert.Single(editor.ToFile().Objects).Get<string>("mob"));
        editor.SetText("combat", 1, 0, "Bats");
        Assert.Equal("Bats", Assert.Single(editor.ToFile().Objects).Get<string>("mob"));
        Assert.True(editor.Toggle("combat", 1, 0));
        Assert.True(editor.Toggle("combat", 1, 0));
        Assert.Equal(FloorOptions.RandomMob, editor.TextOf("combat", 1, 0));
    }

    /// <summary>Pairing two cells makes a teleporter that is one warp in the file, and a cell is in one teleporter at a time.</summary>
    [Fact]
    public void PairedCellsAreOneTeleporterWithTwoEnds()
    {
        FloorEditor editor = Open();

        Assert.True(editor.Pair(2, 1, 0, 1));
        Assert.Equal((0, 1), editor.TeleporterPartner(2, 1));
        Assert.Equal((2, 1), editor.TeleporterPartner(0, 1));
        Assert.True(editor.IsOn(FloorOptions.Teleporter, 0, 1));
        Assert.Equal([FloorObject.Of("warp", 0, 1, null, ("to", new DungeonPoint(2, 1)))], editor.ToFile().Objects);

        // Joining a cell that already has a teleporter cuts the old one.
        Assert.True(editor.Pair(0, 1, 1, 0));
        Assert.Null(editor.TeleporterPartner(2, 1));
        Assert.Null(editor.MarksAt(2, 1));
        Assert.Equal([FloorObject.Of("warp", 1, 0, null, ("to", new DungeonPoint(0, 1)))], editor.ToFile().Objects);

        // A cell cannot be joined to itself, to a cell off the floor or to rock.
        Assert.False(editor.Pair(0, 0, 0, 0));
        Assert.False(editor.Pair(0, 0, 9, 9));
        Assert.True(editor.Toggle(FloorOptions.Inaccessible, 2, 0));
        Assert.False(editor.Pair(0, 0, 2, 0));
        Assert.Null(editor.TeleporterPartner(0, 0));

        // Turning the teleporter off cuts both ends; it cannot be turned on without a partner.
        Assert.True(editor.Toggle(FloorOptions.Teleporter, 1, 0));
        Assert.Empty(editor.ToFile().Objects);
        Assert.Null(editor.MarksAt(0, 1));
        Assert.False(editor.Toggle(FloorOptions.Teleporter, 1, 0));
    }

    /// <summary>Making a paired cell rock cuts its teleporter, and a teleporter survives writing the floor and opening it again.</summary>
    [Fact]
    public void TeleportersAreCutByRockAndKeptByTheFile()
    {
        FloorEditor editor = Open();
        editor.Pair(0, 1, 2, 1);

        Assert.Equal(editor.ToFile().ToJson(), FloorEditor.From(editor.ToFile()).ToFile().ToJson());
        Assert.Equal((0, 1), FloorEditor.From(editor.ToFile()).TeleporterPartner(2, 1));
        Assert.True(editor.Toggle(FloorOptions.Inaccessible, 2, 1));
        Assert.Null(editor.TeleporterPartner(0, 1));
        Assert.Empty(editor.ToFile().Objects);
    }

    /// <summary>A floor that has an old one-way warp, or warps that share a cell, opens with each cell in one teleporter.</summary>
    [Fact]
    public void OldWarpsOpenAsTwoWayTeleporters()
    {
        FloorDocument file = Open().ToFile() with
        {
            Objects =
            [
                FloorObject.Of("warp", 0, 1, null, ("to", new DungeonPoint(2, 1))), FloorObject.Of("warp", 1, 0, null, ("to", new DungeonPoint(2, 1))),
                FloorObject.Of("warp", 0, 0, null, ("to", new DungeonPoint(0, 0))),
            ],
        };
        FloorEditor editor = FloorEditor.From(file);

        Assert.Equal((2, 1), editor.TeleporterPartner(0, 1));
        Assert.Equal((0, 1), editor.TeleporterPartner(2, 1));
        Assert.Null(editor.TeleporterPartner(1, 0));
        Assert.Null(editor.TeleporterPartner(0, 0));
        Assert.Single(editor.ToFile().Objects);
    }

    /// <summary>A floor with every kind of edit is written, loads again and is the same floor.</summary>
    [Fact]
    public void EditedFloorLoadsBackAsTheSameFloor()
    {
        FloorEditor editor = Open();
        editor.Toggle("hdoor:E", 0, 0);
        editor.Toggle("oneway:S", 1, 0);
        editor.Toggle("message", 2, 1);
        editor.SetText("message", 2, 1, "He said \"hello\" + <left>.");
        editor.Toggle("seal", 0, 1);
        editor.Toggle("tp:start", 0, 1);
        editor.Toggle("tp:end", 2, 0);
        string json = editor.ToFile().ToJson();

        string folder = Path.Combine(Path.GetTempPath(), "TvhdEdit-" + Guid.NewGuid().ToString("N"));
        RegistryFiles.Into(Directory.CreateDirectory(folder).FullName);
        try
        {
            using var data = new GameData(folder);
            data.WriteText("Floor.json", json);
            FloorDocument loaded = data.LoadFloor("Floor.json");
            loaded.Validate("Floor.json");

            Assert.Equal(json, FloorEditor.From(loaded).ToFile().ToJson());
            Assert.Equal("He said \"hello\" + <left>.", loaded.Objects.Single(item => item.Id == "message").Get<string>("text"));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>A floor file's objects are checked against the registry: a hidden door must be a door on the floor, a rotator a turn direction that exists.</summary>
    [Fact]
    public void BadObjectsAreRefused()
    {
        FloorDocument floor = Open().ToFile();
        string Refused(FloorObject item) => Assert.Throws<InvalidDataException>(() => (floor with { Objects = [item] }).Validate("f.json")).Message;

        Assert.Contains("not a door", Refused(FloorObject.Of("hiddenDoor", 1, 1, Facing.North)));
        Assert.Contains("off the floor", Refused(FloorObject.Of("hiddenDoor", 9, 1, Facing.West)));
        Assert.Contains("off the floor", Refused(FloorObject.Of("magicSeal", 3, 0)));
        Assert.Contains("CW, CCW", Refused(FloorObject.Of("rotator", 0, 0, null, ("direction", "left"))));
        Assert.Contains("not in the registry", Refused(FloorObject.Of("dragon", 0, 0)));
        Assert.Contains("needs \"text\"", Refused(FloorObject.Of("sign", 0, 0, Facing.North)));
        Assert.Contains("needs a side", Refused(FloorObject.Of("torch", 0, 0)));
        Assert.Contains("must not have a side", Refused(FloorObject.Of("magicSeal", 0, 0, Facing.North)));
        Assert.Contains("which a torch does not have", Refused(FloorObject.Of("torch", 0, 0, Facing.North, ("glow", true))));
        Assert.Contains("must be string", Refused(FloorObject.Of("message", 0, 0, null, ("text", 5))));
    }

    /// <summary>A cell holds one object of a unique type on each side, but any number of objects of different types.</summary>
    [Fact]
    public void ACellHoldsManyObjectsButOneOfAUniqueKindPerSide()
    {
        FloorDocument floor = Open().ToFile();
        FloorObject[] many =
        [
            FloorObject.Of("torch", 0, 0, Facing.North), FloorObject.Of("torch", 0, 0, Facing.East), FloorObject.Of("sign", 0, 0, Facing.North, ("text", "Beware")),
            FloorObject.Of("message", 0, 0, null, ("text", "Hi")), FloorObject.Of("combat", 0, 0, null, ("mob", "Rats")), FloorObject.Of("magicSeal", 0, 0),
        ];

        DungeonFloor built = (floor with { Objects = many }).Validate("f.json");
        Assert.Equal(6, built.ObjectsAt(0, 0).Count);
        Assert.Empty(built.ObjectsAt(1, 0));
        Assert.Contains("there twice", Assert.Throws<InvalidDataException>(
            () => (floor with { Objects = [.. many, FloorObject.Of("torch", 0, 0, Facing.North)] }).Validate("f.json")).Message);
    }

    /// <summary>An object the editor has no option for is kept through editing and saving, and goes with its cell when the cell is cleared.</summary>
    [Fact]
    public void ObjectsWithoutAnOptionSurviveEditing()
    {
        FloorDocument floor = Open().ToFile() with { Objects = [FloorObject.Of("sign", 1, 0, Facing.South, ("text", "Danger")), FloorObject.Of("sign", 2, 0, Facing.South, ("text", "Safe"))] };
        FloorEditor editor = FloorEditor.From(floor);

        Assert.True(editor.Toggle("seal", 1, 0));
        Assert.Equal(3, editor.ToFile().Objects.Length);
        Assert.Contains(FloorObject.Of("sign", 1, 0, Facing.South, ("text", "Danger")), editor.ToFile().Objects);
        Assert.False(editor.IsBlank(1, 0));

        editor.Clear(1, 0);
        Assert.Equal([FloorObject.Of("sign", 2, 0, Facing.South, ("text", "Safe"))], editor.ToFile().Objects);
    }

    /// <summary>A key links to a door only, replaces its link, and loses it when the door, the key or the cell goes.</summary>
    [Fact]
    public void AKeyLinksToOneDoorAndTheLinkFollowsBothEnds()
    {
        FloorEditor editor = Open();
        Assert.True(editor.Toggle("key", 0, 0));
        Assert.True(editor.Toggle("door:E", 1, 0));
        Assert.True(editor.Toggle("door:S", 2, 0));

        Assert.False(editor.LinkKey(0, 0, 0, 0, Facing.East));
        Assert.False(editor.LinkKey(1, 1, 1, 0, Facing.East));
        Assert.True(editor.LinkKey(0, 0, 1, 0, Facing.East));
        Assert.Equal(new DungeonEdgeMark(2, 0, Facing.West), editor.KeyDoorOf(0, 0));
        Assert.True(editor.LinkKey(0, 0, 2, 1, Facing.North));
        Assert.Equal(new DungeonEdgeMark(2, 1, Facing.North), editor.KeyDoorOf(0, 0));
        Assert.Equal(new DungeonEdgeMark(2, 1, Facing.North), Assert.Single(editor.ToFile().Objects).Get<DungeonEdgeMark>("opens"));

        Assert.True(editor.Toggle("door:S", 2, 0));
        Assert.Null(editor.KeyDoorOf(0, 0));
        Assert.True(editor.LinkKey(0, 0, 1, 0, Facing.East));
        Assert.True(editor.Toggle("key", 0, 0));
        Assert.Empty(editor.ToFile().Objects);
        Assert.Null(editor.KeyDoorOf(0, 0));
    }

    /// <summary>A saved key link is read back, and a link to something that is not a door is dropped.</summary>
    [Fact]
    public void KeyLinksSurviveSavingAndBadOnesAreDropped()
    {
        string[] map = ["+#+#+#+", "#  Kd #", "+#+#+#+"];
        var good = new LegacyFloorFile(1, "Test", "In.", new DungeonStart(0, 0, Facing.East), 3, 1, map,
            Notes: [new DungeonCellNotes(1, 0, KeyDoor: new DungeonEdgeMark(2, 0, Facing.West))]).ToDocument();
        FloorObject key = FloorObject.Of("key", 1, 0, null, ("opens", new DungeonEdgeMark(2, 0, Facing.West)));
        Assert.Equal([key], FloorEditor.From(good).ToFile().Objects);
        Assert.Contains("\"opens\": { \"x\": 2, \"y\": 0, \"side\": \"W\" }", good.ToJson());

        FloorDocument bad = good with { Objects = [FloorObject.Of("key", 1, 0, null, ("opens", new DungeonEdgeMark(1, 0, Facing.North)))] };
        Assert.Empty(FloorEditor.From(bad).ToFile().Objects);
        Assert.Throws<InvalidDataException>(() => bad.Validate("Test.json", new DungeonLimits(24, 99)));
        Assert.Throws<InvalidDataException>(() => (good with { Objects = [FloorObject.Of("key", 0, 0, null, ("opens", new DungeonEdgeMark(2, 0, Facing.West)))] }).Validate("Test.json", new DungeonLimits(24, 99)));
        good.Validate("Test.json", new DungeonLimits(24, 99));
    }

    /// <summary>A floor tile can be painted on a cell and is written back; erasing puts a plain floor back.</summary>
    [Fact]
    public void PaintingAFloorTileChangesTheCellAndErasingRestoresIt()
    {
        FloorEditor editor = Open();
        FloorTile pit = FloorRegistry.Default.Tile("floor.pit");

        Assert.True(editor.SetFloorTile(1, 0, pit));
        Assert.Equal(DungeonCell.Pit, editor.CellAt(1, 0));
        Assert.Equal("floor.pit", FloorEditor.From(editor.ToFile()).TileAt(1, 0).Id);

        Assert.True(editor.EraseFloorTile(1, 0));
        Assert.Equal(DungeonCell.Floor, editor.CellAt(1, 0));
    }

    /// <summary>Rock and an exit cannot be painted on the entrance, and a tile of another layer is refused.</summary>
    [Fact]
    public void PaintingRefusesTheEntranceAndWrongLayers()
    {
        FloorEditor editor = Open();
        FloorRegistry registry = FloorRegistry.Default;

        Assert.False(editor.SetFloorTile(0, 0, registry.Tile("floor.rock")));
        Assert.False(editor.SetFloorTile(0, 0, registry.Tile("floor.exit")));
        Assert.False(editor.SetFloorTile(1, 0, registry.Tile("ceiling.stone")));
        Assert.False(editor.SetCeilingTile(1, 0, registry.Tile("floor.pit")));
        Assert.False(editor.SetFloorTile(9, 9, registry.Tile("floor.pit")));
        Assert.Equal(DungeonCell.Floor, editor.CellAt(0, 0));
    }

    /// <summary>Painting rock walls the cell in and painting open floor on rock opens it again.</summary>
    [Fact]
    public void PaintingRockWallsTheCellAndFloorReopensIt()
    {
        FloorEditor editor = Open();
        FloorRegistry registry = FloorRegistry.Default;

        Assert.True(editor.SetFloorTile(2, 1, registry.Tile("floor.rock")));
        Assert.Equal(DungeonCell.Rock, editor.CellAt(2, 1));
        Assert.Equal(DungeonEdge.Wall, editor.EdgeAt(2, 1, Facing.West));

        Assert.True(editor.SetFloorTile(2, 1, registry.Tile("floor.dirt.b")));
        Assert.Equal(DungeonCell.Floor, editor.CellAt(2, 1));
        Assert.Equal("floor.dirt.b", editor.TileAt(2, 1).Id);
    }

    /// <summary>A ceiling painted on a floor that had none creates the ceiling grid, and erasing takes it away again.</summary>
    [Fact]
    public void PaintingACeilingCreatesTheGridAndSavesIt()
    {
        FloorEditor editor = Open();
        FloorRegistry registry = FloorRegistry.Default;
        Assert.Equal("ceiling.none", editor.CeilingTileAt(0, 0).Id);

        Assert.True(editor.SetCeilingTile(1, 1, registry.Tile("ceiling.rock.c")));
        Assert.Equal("ceiling.rock.c", editor.CeilingTileAt(1, 1).Id);
        Assert.Equal("ceiling.none", editor.CeilingTileAt(0, 1).Id);

        FloorDocument saved = FloorDocument.Parse(editor.ToFile().ToJson(), "test.json", registry);
        saved.Validate("test.json", null, registry);
        Assert.Equal("ceiling.rock.c", FloorEditor.From(saved, registry).CeilingTileAt(1, 1).Id);

        Assert.True(editor.EraseCeilingTile(1, 1));
        Assert.Equal("ceiling.none", editor.CeilingTileAt(1, 1).Id);
    }

    /// <summary>A wall painted on a side is the same wall seen from the next cell, and a door beside rock is refused.</summary>
    [Fact]
    public void PaintingAnEdgeSetsItForBothCellsAndRefusesDoorsBesideRock()
    {
        FloorEditor editor = Open();
        FloorRegistry registry = FloorRegistry.Default;

        Assert.True(editor.SetEdgeTile(0, 0, Facing.East, registry.Tile("wall.stone.b")));
        Assert.Equal("wall.stone.b", editor.EdgeTileAt(1, 0, Facing.West).Id);
        Assert.True(editor.SetEdgeTile(1, 0, Facing.West, registry.Tile("door.oak")));
        Assert.Equal(DungeonEdge.Door, editor.EdgeAt(0, 0, Facing.East));

        Assert.True(editor.SetFloorTile(2, 0, registry.Tile("floor.rock")));
        Assert.False(editor.SetEdgeTile(1, 0, Facing.East, registry.Tile("door.steel")));
        Assert.False(editor.SetEdgeTile(1, 0, Facing.East, registry.Tile("edge.open")));
        Assert.False(editor.SetEdgeTile(0, 0, Facing.North, registry.Tile("edge.open")));
        Assert.False(editor.SetEdgeTile(0, 0, Facing.North, registry.Tile("floor.pit")));
    }

    /// <summary>Replacing a door takes its keys and its hidden mark with it, and erasing a side puts back the plain edge.</summary>
    [Fact]
    public void ReplacingADoorUnlinksItsKeysAndErasingRestoresTheEdge()
    {
        FloorEditor editor = Open();
        FloorRegistry registry = FloorRegistry.Default;
        Assert.True(editor.Toggle("door:S", 2, 0));
        Assert.True(editor.Toggle(FloorOptions.Key, 0, 0));
        Assert.True(editor.LinkKey(0, 0, 2, 1, Facing.North));

        Assert.True(editor.SetEdgeTile(2, 0, Facing.South, registry.Tile("wall.plain")));
        Assert.Null(editor.KeyDoorOf(0, 0));

        Assert.True(editor.SetEdgeTile(1, 0, Facing.East, registry.Tile("wall.plain")));
        Assert.True(editor.EraseEdgeTile(1, 0, Facing.East));
        Assert.Equal(DungeonEdge.Open, editor.EdgeAt(1, 0, Facing.East));
        Assert.True(editor.EraseEdgeTile(0, 0, Facing.North));
        Assert.Equal(DungeonEdge.Wall, editor.EdgeAt(0, 0, Facing.North));
    }

    /// <summary>Fill paints the joined cells of one tile and stops at cells of another.</summary>
    [Fact]
    public void FillStopsAtOtherTiles()
    {
        FloorEditor editor = Open();
        FloorRegistry registry = FloorRegistry.Default;
        Assert.True(editor.SetFloorTile(1, 0, registry.Tile("floor.pit")));
        Assert.True(editor.SetFloorTile(1, 1, registry.Tile("floor.pit")));

        Assert.Equal(2, editor.FillFloor(0, 1, registry.Tile("floor.dirt.a")));
        Assert.Equal("floor.dirt.a", editor.TileAt(0, 0).Id);
        Assert.Equal("floor.pit", editor.TileAt(1, 0).Id);
        Assert.Equal("floor.plain", editor.TileAt(2, 0).Id);

        Assert.Equal(6, editor.FillCeiling(0, 0, registry.Tile("ceiling.rock.a")));
        Assert.Equal("ceiling.rock.a", editor.CeilingTileAt(2, 1).Id);
        Assert.Equal(0, editor.FillFloor(0, 1, registry.Tile("floor.dirt.a")));
    }

    /// <summary>A room outlines the edges round a rectangle only.</summary>
    [Fact]
    public void ARoomWallsItsOutlineOnly()
    {
        FloorEditor editor = Open();
        FloorTile wall = FloorRegistry.Default.Tile("wall.stone.c");

        Assert.True(editor.OutlineRoom(0, 0, 1, 1, wall));
        Assert.Equal("wall.stone.c", editor.EdgeTileAt(1, 0, Facing.East).Id);
        Assert.Equal("wall.stone.c", editor.EdgeTileAt(0, 1, Facing.South).Id);
        Assert.Equal(DungeonEdge.Open, editor.EdgeAt(0, 0, Facing.East));
    }

    /// <summary>Each side has one letter and each letter one side, and a one-way door opens for the way its name says.</summary>
    [Fact]
    public void SidesAndTheirLettersMatchBothWays()
    {
        Assert.Equal("NESW", string.Concat(Enum.GetValues<Facing>().Select(FloorOptions.Letter)));
        Assert.All(Enum.GetValues<Facing>(), side => Assert.Equal(side, FloorOptions.SideOf(FloorOptions.Letter(side))));
        Assert.Null(FloorOptions.SideOf('X'));
        Assert.Null(FloorOptions.SideOf('n'));
        Assert.Equal(
            [DungeonEdge.OneWayNorth, DungeonEdge.OneWayEast, DungeonEdge.OneWaySouth, DungeonEdge.OneWayWest],
            Enum.GetValues<Facing>().Select(DungeonEdges.OneWayToward));
    }
}
