// 261210_code
// 261210_documentation

namespace Dungine.Rules;

/// <summary>The grids of a floor, as rows of characters whose meaning the floor's <see cref="FloorLegend"/> gives.</summary>
/// <param name="Floor">What each cell is: <c>Height</c> rows of <c>Width</c> characters.</param>
/// <param name="Ceiling">What is over each cell, in the same shape, or <see langword="null"/> for a floor with no ceiling layer.</param>
/// <param name="Edges">
/// The floor at twice the cells' size plus one: <c>2 * Height + 1</c> rows of <c>2 * Width + 1</c> characters. Character
/// <c>2 * x</c> of row <c>2 * y + 1</c> is the edge to the west of the cell in column <c>x</c> and row <c>y</c>, and character
/// <c>2 * x + 1</c> of row <c>2 * y</c> the edge to its north. The characters where both are even are corners, <c>+</c>, and
/// where both are odd are the cells' places, which are spaces.
/// </param>
internal sealed record FloorLayers(string[] Floor, string[]? Ceiling, string[] Edges);

/// <summary>
/// A dungeon floor file, version 2, such as AppData/DungeonCrawler/DungeonMap/Floor01.json: the floor's size, its entrance,
/// three grids of tiles (floor, ceiling and edges, each with its own legend from characters to registry ids) and a list of
/// objects. Any cell can mix any floor, ceiling and walls, and hold any number of objects. A floor written in the first
/// format, which has no <c>version</c>, is converted when it is read.
/// </summary>
/// <param name="Floor">The floor's number, from 1.</param>
/// <param name="Name">The floor's name, shown beside the view.</param>
/// <param name="EntryMessage">The first line of the message log when the party arrives.</param>
/// <param name="Start">Where the party starts, and the settings of its entrance.</param>
/// <param name="Width">The number of cells across.</param>
/// <param name="Height">The number of cells down.</param>
/// <param name="Legend">What the characters of the grids mean.</param>
/// <param name="Layers">The grids.</param>
/// <param name="Objects">The things placed on the floor.</param>
internal sealed partial record FloorDocument(
    int Floor, string Name, string EntryMessage, DungeonStart Start, int Width, int Height,
    FloorLegend Legend, FloorLayers Layers, FloorObject[] Objects)
{
    /// <summary>The version this class reads and always writes.</summary>
    public const int Version = 2;

    /// <summary>The size of the wall texture set.</summary>
    internal const int WallStyleCount = 4;

    /// <summary>The size of the dirt floor texture set.</summary>
    internal const int DirtStyleCount = 4;

    /// <summary>The character at a corner of four cells in the edges grid.</summary>
    public const char Corner = '+';

    /// <summary>The character at a cell's place in the edges grid.</summary>
    public const char CellPlace = ' ';

    /// <summary>Gives the id of the tile a cell's floor is made of.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The id the legend gives the cell's character.</returns>
    public string CellTileId(int x, int y) => Legend.Floor[Layers.Floor[y][x]];

    /// <summary>Gives the id of the tile at a place of the edges grid.</summary>
    /// <param name="row">The row of the grid, from 0 at the top.</param>
    /// <param name="column">The character of the row, from 0 at the left.</param>
    /// <returns>The id the legend gives the character there.</returns>
    public string EdgeTileId(int row, int column) => Legend.Edges[Layers.Edges[row][column]];

    /// <summary>Gives each wall that has no texture style one, chosen at random, leaving the others as they are.</summary>
    /// <param name="registry">The registry; the one beside the game if none is given.</param>
    /// <returns>The floor with its plain walls drawn as stone styles.</returns>
    public FloorDocument WithWallStyles(FloorRegistry? registry = null)
    {
        registry ??= FloorRegistry.Default;
        FloorLegend legend = Legend.Copy();
        IReadOnlyList<FloorTile> styles = registry.WallTiles;
        string[] edges = (string[])Layers.Edges.Clone();
        for (int row = 0; row < edges.Length; row++)
        {
            char[]? styled = null;
            // Odd columns on even rows and even columns on odd rows are shared edges.
            for (int column = 1 - row % 2; column < edges[row].Length; column += 2)
            {
                if (legend.Edges[edges[row][column]] != FloorRegistry.PlainWallId)
                    continue;

                styled ??= edges[row].ToCharArray();
                styled[column] = legend.CharFor(styles[Random.Shared.Next(styles.Count)]);
            }

            if (styled is not null)
                edges[row] = new string(styled);
        }

        return this with { Legend = legend, Layers = Layers with { Edges = edges } };
    }

    /// <summary>Fills every plain open floor cell with a randomly chosen dirt texture, leaving every other cell as it is.</summary>
    /// <param name="registry">The registry; the one beside the game if none is given.</param>
    /// <returns>The floor with its open cells drawn as dirt.</returns>
    public FloorDocument WithDirtFloor(FloorRegistry? registry = null)
    {
        registry ??= FloorRegistry.Default;
        FloorLegend legend = Legend.Copy();
        IReadOnlyList<FloorTile> dirt = registry.DirtTiles;
        string[] rows = [.. Layers.Floor.Select(row => new string([.. row.Select(
            character => legend.Floor[character] == FloorRegistry.PlainFloorId ? legend.CharFor(dirt[Random.Shared.Next(dirt.Count)]) : character)]))];
        return this with { Legend = legend, Layers = Layers with { Floor = rows } };
    }

    /// <summary>The characters that stand for edges in the edges grid: not its corners, and not the cells' places.</summary>
    /// <param name="edges">The edges grid.</param>
    /// <returns>The characters, one for each edge.</returns>
    internal static IEnumerable<char> EdgeCharacters(string[] edges) =>
        edges.SelectMany((row, y) => row.Where((_, x) => (x + y) % 2 == 1));

    /// <summary>Puts a list of objects in the order a file keeps them: by row, then column, then the registry's order of types, then side.</summary>
    /// <param name="objects">The objects.</param>
    /// <param name="registry">The registry.</param>
    /// <returns>The objects, sorted.</returns>
    internal static FloorObject[] Sorted(IEnumerable<FloorObject> objects, FloorRegistry registry) =>
        [.. objects.OrderBy(item => item.Y).ThenBy(item => item.X).ThenBy(item => registry.FindObject(item.Id)?.Order ?? int.MaxValue)
            .ThenBy(item => item.Side)];
}
