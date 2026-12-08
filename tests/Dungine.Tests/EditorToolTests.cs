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
}
