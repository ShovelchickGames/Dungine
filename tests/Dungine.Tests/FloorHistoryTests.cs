// 261211_code
// 261211_documentation

using Dungine.Rules;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests the undo and redo of a floor in the map editor.</summary>
public class FloorHistoryTests
{
    private static FloorEditor Open() => FloorEditor.From(new LegacyFloorFile(
        1, "Test", "In.", new DungeonStart(0, 0, Facing.North), 3, 2,
        ["+#+#+#+", "#     #", "+ + + +", "#     #", "+#+#+#+"]).ToDocument());

    /// <summary>Changes made while a stroke is open are one step, and undo and redo walk back and forward over it.</summary>
    [Fact]
    public void AStrokeIsOneStepThatCanBeUndoneAndRedone()
    {
        FloorEditor editor = Open();
        var history = new FloorHistory(editor.ToFile());
        FloorRegistry registry = FloorRegistry.Default;

        editor.SetFloorTile(1, 0, registry.Tile("floor.pit"));
        history.Observe(editor, false);
        editor.SetFloorTile(2, 0, registry.Tile("floor.pit"));
        history.Observe(editor, false);
        history.Observe(editor, true);
        Assert.True(history.CanUndo);
        Assert.False(history.CanRedo);

        FloorEditor back = FloorEditor.From(history.Undo(editor.ToFile())!);
        history.Resync(back);
        Assert.Equal(DungeonCell.Floor, back.CellAt(1, 0));
        Assert.Equal(DungeonCell.Floor, back.CellAt(2, 0));
        Assert.False(history.CanUndo);
        Assert.True(history.CanRedo);

        FloorEditor forward = FloorEditor.From(history.Redo(back.ToFile())!);
        history.Resync(forward);
        Assert.Equal(DungeonCell.Pit, forward.CellAt(2, 0));
        Assert.True(history.CanUndo);
    }

    /// <summary>A change that is put back before the stroke ends leaves no step, and a new change drops what could be redone.</summary>
    [Fact]
    public void ARevertedStrokeIsNoStepAndANewChangeClearsRedo()
    {
        FloorEditor editor = Open();
        var history = new FloorHistory(editor.ToFile());
        FloorRegistry registry = FloorRegistry.Default;

        editor.SetFloorTile(1, 0, registry.Tile("floor.pit"));
        history.Observe(editor, false);
        editor.SetFloorTile(1, 0, registry.Tile("floor.plain"));
        history.Observe(editor, true);
        Assert.False(history.CanUndo);

        editor.SetFloorTile(1, 0, registry.Tile("floor.pit"));
        history.Observe(editor, true);
        FloorEditor back = FloorEditor.From(history.Undo(editor.ToFile())!);
        history.Resync(back);
        Assert.True(history.CanRedo);

        back.SetFloorTile(0, 1, registry.Tile("floor.pit"));
        history.Observe(back, true);
        Assert.False(history.CanRedo);
    }
}
