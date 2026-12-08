// 261208_code
// 261208_documentation

using Dungine.Rules;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests for picking an option in the map editor and then clicking squares.</summary>
public class EditorToolTests
{
    private static FloorEditor Blank() => FloorEditor.From(FloorLibrary.Blank(1, "Floor 1", 4, 4));

    /// <summary>A door tool with no side ticked places nothing; with sides ticked it adds the missing ones, then removes them all.</summary>
    [Fact]
    public void DoorToolWorksOnTheTickedSides()
    {
        FloorEditor floor = Blank();
        var tool = new EditorTool(FloorOptions.VisibleDoor, true);
        string north = FloorOptions.ForSide(FloorOptions.VisibleDoor, Facing.North);
        string east = FloorOptions.ForSide(FloorOptions.VisibleDoor, Facing.East);

        Assert.Equal(ToolResult.NoSide, tool.Apply(floor, 1, 1));

        tool = tool.Flip(Facing.North).Flip(Facing.East);
        Assert.True(tool.Holds(north) && tool.Holds(east));
        Assert.False(tool.Holds(FloorOptions.ForSide(FloorOptions.VisibleDoor, Facing.South)));
        floor.Toggle(north, 1, 1);

        Assert.Equal(ToolResult.Done, tool.Apply(floor, 1, 1));
        Assert.True(floor.IsOn(north, 1, 1) && floor.IsOn(east, 1, 1));

        Assert.Equal(ToolResult.Done, tool.Apply(floor, 1, 1));
        Assert.False(floor.IsOn(north, 1, 1) || floor.IsOn(east, 1, 1));
    }

    /// <summary>A plain tool places on one click and removes on the next, and is refused where its option cannot go.</summary>
    [Fact]
    public void PlainToolPlacesAndRemoves()
    {
        FloorEditor floor = Blank();
        var pit = new EditorTool(FloorOptions.Pit, false);

        pit.Apply(floor, 2, 2);
        Assert.True(floor.IsOn(FloorOptions.Pit, 2, 2));
        pit.Apply(floor, 2, 2);
        Assert.False(floor.IsOn(FloorOptions.Pit, 2, 2));

        floor.Toggle(FloorOptions.Inaccessible, 2, 2);
        Assert.Equal(ToolResult.Refused, new EditorTool(FloorOptions.MagicSeal, false).Apply(floor, 2, 2));
    }

    /// <summary>A drag paints every square on its line, adding or taking off, and passes over squares where the option cannot go.</summary>
    [Fact]
    public void DragPaintsTheSquaresOnItsLine()
    {
        FloorEditor floor = Blank();
        var dark = new EditorTool(FloorOptions.Darkness, false);
        floor.Toggle(FloorOptions.Darkness, 1, 1);

        dark.Paint(floor, (0, 0), (3, 3), true);

        Assert.All(Enumerable.Range(0, 4), i => Assert.True(floor.IsOn(FloorOptions.Darkness, i, i)));
        Assert.False(floor.IsOn(FloorOptions.Darkness, 1, 0));

        dark.Paint(floor, (3, 3), (9, 9), false);
        dark.Paint(floor, (1, 1), (1, 1), false);
        Assert.False(floor.IsOn(FloorOptions.Darkness, 3, 3) || floor.IsOn(FloorOptions.Darkness, 1, 1));
        Assert.True(floor.IsOn(FloorOptions.Darkness, 0, 0));
    }

    /// <summary>Clearing a square removes what it is, its marks, its teleporter and its doors, and leaves the floor's edge walled.</summary>
    [Fact]
    public void ClearingASquareLeavesItBlank()
    {
        FloorEditor floor = Blank();
        Assert.True(floor.IsBlank(0, 0));
        string west = FloorOptions.ForSide(FloorOptions.HiddenDoor, Facing.West);
        string east = FloorOptions.ForSide(FloorOptions.VisibleDoor, Facing.East);
        floor.Toggle(west, 0, 0);
        floor.Toggle(east, 0, 0);
        floor.Toggle(FloorOptions.Pit, 0, 0);
        floor.Toggle(FloorOptions.Message, 0, 0);
        floor.Pair(0, 0, 2, 2);
        Assert.False(floor.IsBlank(0, 0));

        floor.Clear(0, 0);

        Assert.True(floor.IsBlank(0, 0));
        Assert.Null(floor.TeleporterPartner(2, 2));
        Assert.Equal(DungeonEdge.Wall, floor.EdgeAt(0, 0, Facing.West));
        Assert.Equal(DungeonEdge.Open, floor.EdgeAt(0, 0, Facing.East));
        floor.ToFile().Validate("Test.json");
    }

    /// <summary>A message tool keeps the words of a message already there.</summary>
    [Fact]
    public void MessageToolKeepsTheWords()
    {
        FloorEditor floor = Blank();
        var tool = new EditorTool(FloorOptions.Message, false);
        tool.Apply(floor, 1, 1);
        floor.SetText(FloorOptions.Message, 1, 1, "HELLO");

        Assert.Equal(ToolResult.Done, tool.Apply(floor, 1, 1));
        Assert.Equal("HELLO", floor.TextOf(FloorOptions.Message, 1, 1));
    }

    /// <summary>A combat tool places its mob, changes another combat to it, and removes its own.</summary>
    [Fact]
    public void CombatToolPlacesItsMob()
    {
        FloorEditor floor = Blank();
        var random = new EditorTool(FloorOptions.Combat, false);
        EditorTool rat = random with { Mob = "Rat" };

        random.Apply(floor, 1, 1);
        rat.Apply(floor, 1, 1);
        Assert.Equal("Rat", floor.TextOf(FloorOptions.Combat, 1, 1));
        rat.Apply(floor, 1, 1);
        Assert.False(floor.IsOn(FloorOptions.Combat, 1, 1));
    }

    /// <summary>The glow is brightest at its two heads, opposite each other, and moves round with the phase.</summary>
    [Fact]
    public void GlowHasTwoHeadsThatMove()
    {
        Assert.Equal(1, Dungine.Scenes.GlowOutline.Intensity(0.25f, 0.25f), 3);
        Assert.Equal(1, Dungine.Scenes.GlowOutline.Intensity(0.75f, 0.25f), 3);
        Assert.True(Dungine.Scenes.GlowOutline.Intensity(0.25f, 0.5f) < 0.5f);
        Assert.InRange(Dungine.Scenes.GlowOutline.Intensity(0.6f, 0.1f), 0.2f, 1f);
    }
}
