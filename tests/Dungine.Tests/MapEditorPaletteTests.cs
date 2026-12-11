// 261211_code
// 261211_documentation

using Dungine.Rules;
using Dungine.Scenes;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests the parts of the map editor's palette that need no screen.</summary>
public class MapEditorPaletteTests
{
    /// <summary>A tile's name is its id without the layer in front, in words.</summary>
    [Theory]
    [InlineData("floor.plain", "Plain")]
    [InlineData("floor.dirt.a", "Dirt A")]
    [InlineData("floor.stairs.down", "Stairs Down")]
    [InlineData("ceiling.rock.c", "Rock C")]
    public void ATileIsNamedFromItsId(string id, string name) =>
        Assert.Equal(name, MapEditorPalette.NameOf(FloorRegistry.Default.Tile(id)));

    /// <summary>Every floor and ceiling tile the registry lists has a place in the palette, in the registry's order.</summary>
    [Fact]
    public void EveryTileOfTheTileLayersIsListed()
    {
        FloorRegistry registry = FloorRegistry.Default;
        Assert.Contains(registry.Tiles, tile => tile.Layer == FloorLayer.Floor);
        Assert.Contains(registry.Tiles, tile => tile.Layer == FloorLayer.Ceiling);
        Assert.All(registry.Tiles.Where(tile => tile.Layer == FloorLayer.Floor),
            tile => Assert.True(MapEditorPalette.ToEditorTile(tile.Cell) != EditorTile.Empty || tile.Cell == DungeonCell.Floor));
    }
}
