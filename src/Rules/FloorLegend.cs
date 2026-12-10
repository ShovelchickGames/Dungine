// 261210_code
// 261210_documentation

namespace Dungine.Rules;

/// <summary>The three grids of a floor file, each with its own legend.</summary>
internal enum FloorGrid
{
    /// <summary>One character for each cell: <c>layers.floor</c>.</summary>
    Floor,
    /// <summary>One character for each cell, optional: <c>layers.ceiling</c>.</summary>
    Ceiling,
    /// <summary>The cells, edges and corners at twice the size plus one: <c>layers.edges</c>.</summary>
    Edges,
}

/// <summary>
/// What each character of a floor's grids means: for each grid, a table from a character to the id of a registry tile.
/// The tables belong to the floor, so a floor can be read without knowing the usual characters, and each grid has its
/// own, because a letter that is a stair in the floor grid can be a wall in the edges grid.
/// </summary>
internal sealed class FloorLegend
{
    // Characters that a new entry may take when its usual one is in use; '+' is the corner of the edges grid.
    private const string Spare = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!$%&*=?@^_`|~:;,.<>/\\-";

    /// <summary>The floor grid's table.</summary>
    public Dictionary<char, string> Floor { get; init; } = [];

    /// <summary>The ceiling grid's table.</summary>
    public Dictionary<char, string> Ceiling { get; init; } = [];

    /// <summary>The edges grid's table.</summary>
    public Dictionary<char, string> Edges { get; init; } = [];

    /// <summary>Gets one grid's table.</summary>
    /// <param name="grid">The grid.</param>
    /// <returns>The table.</returns>
    public Dictionary<char, string> Of(FloorGrid grid) => grid switch { FloorGrid.Floor => Floor, FloorGrid.Ceiling => Ceiling, _ => Edges };

    /// <summary>Copies the legend, so that one copy can change without the other.</summary>
    /// <returns>The copy.</returns>
    public FloorLegend Copy() => new() { Floor = new(Floor), Ceiling = new(Ceiling), Edges = new(Edges) };

    /// <summary>Finds the character a tile has in its grid, giving it one if it has none yet.</summary>
    /// <param name="tile">The tile.</param>
    /// <returns>Its usual character if that is free in the grid, otherwise the first spare one.</returns>
    public char CharFor(FloorTile tile)
    {
        Dictionary<char, string> table = Of(tile.Grid);
        foreach ((char character, string id) in table)
        {
            if (id == tile.Id)
                return character;
        }

        char chosen = !table.ContainsKey(tile.Glyph) ? tile.Glyph : Spare.First(candidate => !table.ContainsKey(candidate));
        table[chosen] = tile.Id;
        return chosen;
    }

    /// <summary>Keeps only the characters a set of rows uses.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="characters">The characters the grid's cells or edges use.</param>
    /// <returns>The table with its unused characters left out, in character order.</returns>
    public SortedDictionary<char, string> UsedBy(FloorGrid grid, IEnumerable<char> characters)
    {
        var used = characters.ToHashSet();
        return new SortedDictionary<char, string>(Of(grid).Where(entry => used.Contains(entry.Key)).ToDictionary(entry => entry.Key, entry => entry.Value));
    }
}
