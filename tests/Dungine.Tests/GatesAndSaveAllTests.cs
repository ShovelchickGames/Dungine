// 261210_code
// 261208_documentation

using Dungine.Data;
using Dungine.Rules;
using Dungine.Scenes;
using Xunit;

namespace Dungine.Tests;

/// <summary>The entrance and exit of a floor, and the unsaved floors the map editor holds.</summary>
public sealed class GatesAndSaveAllTests : IDisposable
{
    private const string First = "Floors/Floor01.json";
    private const string Second = "Floors/Floor02.json";
    private readonly string _root = RegistryFiles.Into(Directory.CreateTempSubdirectory("dungine-gates").FullName);

    /// <inheritdoc/>
    public void Dispose() => Directory.Delete(_root, true);

    /// <summary>The entrance moves to the square it is set on, and that is where the party starts in the saved floor.</summary>
    [Fact]
    public void SettingTheEntranceMovesTheStart()
    {
        var editor = FloorEditor.From(FloorLibrary.Blank(1, "Floor 1", 4, 4));

        Assert.True(editor.IsOn(FloorOptions.Entrance, 0, 3));
        Assert.True(editor.Toggle(FloorOptions.Entrance, 2, 1));

        Assert.False(editor.IsOn(FloorOptions.Entrance, 0, 3));
        FloorDocument file = editor.ToFile();
        Assert.Equal(new DungeonStart(2, 1, Facing.North), file.Start);
        Assert.Equal(EditorTile.Entrance, CellLook.Of(editor, 2, 1).Layers().Tile);
    }

    /// <summary>An exit is written in the map; it cannot share the entrance's square, nor the entrance a rock's.</summary>
    [Fact]
    public void ExitsAreSavedAndKeptApartFromTheEntrance()
    {
        var editor = FloorEditor.From(FloorLibrary.Blank(1, "Floor 1", 4, 4));

        Assert.False(editor.Toggle(FloorOptions.Exit, 0, 3));
        Assert.True(editor.Toggle(FloorOptions.Exit, 1, 0));
        Assert.False(editor.Toggle(FloorOptions.Entrance, 1, 0));
        Assert.True(editor.Toggle(FloorOptions.Inaccessible, 3, 3));
        Assert.False(editor.Toggle(FloorOptions.Entrance, 3, 3));

        DungeonFloor floor = editor.ToFile().Validate("Test.json");
        Assert.Equal(DungeonCell.Exit, floor.CellAt(1, 0));
        Assert.Equal(EditorTile.Exit, CellLook.Of(editor, 1, 0).Layers().Tile);
        Assert.True(editor.Toggle(FloorOptions.Exit, 1, 0));
        Assert.Equal(DungeonCell.Floor, editor.CellAt(1, 0));
    }

    /// <summary>Changes stay with each floor while another is open, and saving writes them and leaves nothing changed.</summary>
    [Fact]
    public void ChangesToSeveralFloorsAreKeptAndSaved()
    {
        using GameData data = TwoFloors();
        var edits = new FloorEdits();

        edits.Open(data, Second, new DungeonLimits(32, 99)).Toggle(FloorOptions.Pit, 1, 1);
        edits.Open(data, First, new DungeonLimits(32, 99)).Toggle(FloorOptions.Exit, 2, 2);

        Assert.True(edits.Open(data, Second, new DungeonLimits(32, 99)).IsOn(FloorOptions.Pit, 1, 1));
        Assert.Equal([First, Second], edits.Changed());
        foreach (string file in edits.Changed())
            edits.Save(data, file);

        Assert.Empty(edits.Changed());
        Assert.Equal(DungeonCell.Exit, data.LoadFloor(First).Validate(First).CellAt(2, 2));
        Assert.Equal(DungeonCell.Pit, data.LoadFloor(Second).Validate(Second).CellAt(1, 1));
    }

    /// <summary>Discarded changes are gone: the floor opens as its file is.</summary>
    [Fact]
    public void ClearingDiscardsChanges()
    {
        using GameData data = TwoFloors();
        var edits = new FloorEdits();
        edits.Open(data, First, new DungeonLimits(32, 99)).Toggle(FloorOptions.Pit, 1, 1);

        edits.Clear();

        Assert.Empty(edits.Changed());
        Assert.False(edits.Open(data, First, new DungeonLimits(32, 99)).IsOn(FloorOptions.Pit, 1, 1));
    }

    /// <summary>Saving styles new walls only, and the resulting edge artwork survives a reload and further edits.</summary>
    [Fact]
    public void WallStylesSurviveSaveReloadAndAdjacentEdits()
    {
        const string file = "Floors/Floor01.json";
        using GameData data = TwoFloors();
        var limits = new DungeonLimits(32, 99);
        var edits = new FloorEdits();
        FloorEditor editor = edits.Open(data, file, limits);
        Assert.True(editor.Toggle(FloorOptions.Inaccessible, 1, 1));
        edits.Save(data, file);
        Assert.Empty(edits.Changed());

        FloorDocument first = data.LoadFloor(file);
        string wall = first.EdgeTileId(3, 4);
        Assert.StartsWith("wall.stone.", wall);
        int style = wall[^1] - 'a';
        DungeonFloor floor = first.Validate(file);
        Assert.Equal(DungeonEdge.Wall, floor.EdgeToward(2, 1, Facing.West));
        Assert.Equal(style, floor.WallStyleAt(1, 1, Facing.East));
        Assert.Equal(style, floor.WallStyleAt(2, 1, Facing.West));
        var view = new Microsoft.Xna.Framework.Rectangle(0, 0, 600, 400);
        Assert.Contains(DungeonViewGeometry.Build(floor, new DungeonPosition(2, 1, Facing.West), view, 4, 0.6f),
            face => face.Kind == DungeonFaceKind.Front && face.WallStyle == style);

        edits.Clear();
        editor = edits.Open(data, file, limits);
        Assert.True(editor.Toggle(FloorOptions.Inaccessible, 2, 1));
        edits.Save(data, file);
        Assert.Equal(wall, data.LoadFloor(file).EdgeTileId(3, 4));

        editor.Clear(2, 1);
        editor.Clear(1, 1);
        Assert.Equal("edge.open", editor.ToFile().EdgeTileId(3, 4));
        Assert.True(editor.Toggle(FloorOptions.Inaccessible, 1, 1));
        Assert.Equal("wall.plain", editor.ToFile().EdgeTileId(3, 4));
        edits.Save(data, file);
        Assert.StartsWith("wall.stone.", data.LoadFloor(file).EdgeTileId(3, 4));
    }

    private GameData TwoFloors()
    {
        var data = new GameData(_root);
        data.WriteText(First, FloorLibrary.Blank(1, "Floor 1", 4, 4).ToJson());
        data.WriteText(Second, FloorLibrary.Blank(2, "Floor 2", 4, 4).ToJson());
        return data;
    }
}
