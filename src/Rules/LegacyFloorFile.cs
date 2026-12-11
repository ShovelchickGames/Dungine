// 261211_code
// 261211_documentation

using Dungine.Data;

namespace Dungine.Rules;

/// <summary>A teleporter in the first floor format: two cells of the same floor that send the party to each other.</summary>
/// <param name="From">One end of the teleporter.</param>
/// <param name="To">The other end; the party entering either end arrives in the other.</param>
internal sealed record DungeonWarp(DungeonPoint From, DungeonPoint To);

/// <summary>What a designer has noted about one cell of a floor in the first floor format, besides its kind: only the things that are set are written.</summary>
/// <param name="X">The column, counted from 0 at the left.</param>
/// <param name="Y">The row, counted from 0 at the top.</param>
/// <param name="MagicSeal">Whether the cell has a magic seal.</param>
/// <param name="Message">The words shown when the party arrives, or <see langword="null"/> for none.</param>
/// <param name="Comment">A note for the designer, never shown to the player, or <see langword="null"/>.</param>
/// <param name="Key">The name an older editor gave a key. It is only read so older floors still load; it is ignored.</param>
/// <param name="Rotator">Which way a turn table spins, <c>CW</c> or <c>CCW</c>, or <see langword="null"/>.</param>
/// <param name="Combat">The mob the party meets here, a mob's folder name or <c>Random</c>, or <see langword="null"/> for no combat.</param>
/// <param name="SpecialEvent">Whether a special event happens here.</param>
/// <param name="Torches">The sides of the cell that have a torch on the wall, as letters in the order <c>NESW</c> (such as <c>NE</c>), or <see langword="null"/> for none.</param>
/// <param name="KeyDoor">For a key cell, the door the key opens, or <see langword="null"/> for a key that opens nothing.</param>
internal sealed record DungeonCellNotes(
    int X, int Y, bool MagicSeal = false, string? Message = null, string? Comment = null, string? Key = null,
    string? Rotator = null, string? Combat = null, bool SpecialEvent = false, string? Torches = null, DungeonEdgeMark? KeyDoor = null);

/// <summary>
/// A dungeon floor file in the first format, which has no <c>version</c>: one character grid whose cells sit at the odd
/// positions with the edges between them, and fixed lists of notes, warps and hidden doors. Floors in it are still read,
/// by converting them to a <see cref="FloorDocument"/> with <see cref="ToDocument"/>; nothing writes it.
/// </summary>
/// <param name="Floor">The floor's number, from 1.</param>
/// <param name="Name">The floor's name, shown beside the view.</param>
/// <param name="EntryMessage">The first line of the message log when the party arrives.</param>
/// <param name="Start">Where the party starts.</param>
/// <param name="Width">The number of cells across.</param>
/// <param name="Height">The number of cells down.</param>
/// <param name="Map">
/// The floor from the top down, drawn at twice the cells' size plus one, so there are <c>2 * Height + 1</c> rows of
/// <c>2 * Width + 1</c> characters. The cell in column <c>x</c> and row <c>y</c> is at character <c>2 * x + 1</c> of row
/// <c>2 * y + 1</c>; the edges between cells are at the other positions where one of the two is odd, and the corners are <c>+</c>.
/// </param>
/// <param name="Warps">The cells that send the party to another cell. Optional.</param>
/// <param name="Hidden">The doors in <paramref name="Map"/> that stay hidden until found. Optional.</param>
/// <param name="Notes">What is set on cells besides their kind. Optional.</param>
internal sealed record LegacyFloorFile(
    int Floor, string Name, string EntryMessage, DungeonStart Start, int Width, int Height, string[] Map,
    DungeonWarp[]? Warps = null, DungeonEdgeMark[]? Hidden = null, DungeonCellNotes[]? Notes = null)
{
    /// <summary>Converts the floor to the current format. The characters of the map keep their meaning, in legends of their own.</summary>
    /// <param name="registry">The registry; the one beside the game if none is given.</param>
    /// <param name="file">The file named in an error.</param>
    /// <returns>The floor, not yet checked beyond the shape and characters of its map.</returns>
    /// <exception cref="InvalidDataException">The size or the map's shape is wrong, or a character is not one the first format knew.</exception>
    public FloorDocument ToDocument(FloorRegistry? registry = null, string file = "floor.json")
    {
        registry ??= FloorRegistry.Default;
        if (Width < 1 || Height < 1)
            throw new InvalidDataException($"{file}: \"width\" and \"height\" must be at least 1.");
        if (Map.Length != 2 * Height + 1)
            throw new InvalidDataException($"{file}: \"map\" has {Map.Length} rows; a floor {Height} cells high needs {2 * Height + 1}.");

        var legend = new FloorLegend();
        var cells = new string[Height];
        var edges = new string[Map.Length];
        for (int row = 0; row < Map.Length; row++)
        {
            if (Map[row].Length != 2 * Width + 1)
                throw new InvalidDataException($"{file}: map row {row} is {Map[row].Length} characters long; a floor {Width} cells wide needs {2 * Width + 1}.");

            var cellRow = new char[row % 2 == 1 ? Width : 0];
            var edgeRow = new char[Map[row].Length];
            for (int column = 0; column < edgeRow.Length; column++)
            {
                char c = Map[row][column];
                bool corner = row % 2 == 0 && column % 2 == 0, cell = row % 2 == 1 && column % 2 == 1;
                if (corner)
                {
                    if (c != FloorDocument.Corner)
                        throw new InvalidDataException($"{file}: map row {row}, character {column} holds '{c}', which is not a corner, which must be '{FloorDocument.Corner}'.");
                    edgeRow[column] = c;
                    continue;
                }

                FloorTile? tile = registry.FindByGlyph(cell ? FloorGrid.Floor : FloorGrid.Edges, c);
                if (tile is null)
                    throw new InvalidDataException($"{file}: map row {row}, character {column} holds '{c}', which is not {(cell ? "a cell" : "an edge")}.");
                if (cell)
                {
                    cellRow[column / 2] = legend.CharFor(tile);
                    edgeRow[column] = FloorDocument.CellPlace;
                }
                else
                {
                    edgeRow[column] = legend.CharFor(tile);
                }
            }

            edges[row] = new string(edgeRow);
            if (row % 2 == 1)
                cells[row / 2] = new string(cellRow);
        }

        return new FloorDocument(Floor, Name, EntryMessage, Start, Width, Height, legend, new FloorLayers(cells, null, edges),
            FloorDocument.Sorted(Objects(file), registry));
    }

    /// <summary>Checks and reads the floor, as <see cref="FloorDocument.Validate"/> does for the current format.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <param name="limits">The most cells across or down and the highest floor number; <see langword="null"/> for no limit.</param>
    /// <returns>The floor.</returns>
    /// <exception cref="InvalidDataException">The floor is not valid.</exception>
    public DungeonFloor Validate(string file, DungeonLimits? limits = null) => ToDocument(null, file).Validate(file, limits);

    /// <summary>Turns every note, warp and hidden door into an object of its own.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <returns>The objects.</returns>
    /// <exception cref="InvalidDataException">A note's torches name a side twice or a letter that is not a side.</exception>
    private IEnumerable<FloorObject> Objects(string file)
    {
        foreach (DungeonCellNotes note in Notes ?? [])
        {
            if (note.MagicSeal)
                yield return FloorObject.Of("magicSeal", note.X, note.Y);
            if (note.Message is not null)
                yield return FloorObject.Of("message", note.X, note.Y, null, ("text", note.Message));
            if (note.Comment is not null)
                yield return FloorObject.Of("comment", note.X, note.Y, null, ("text", note.Comment));
            if (note.KeyDoor is { } door)
                yield return FloorObject.Of("key", note.X, note.Y, null, ("opens", door));
            if (note.Rotator is not null)
                yield return FloorObject.Of("rotator", note.X, note.Y, null, ("direction", note.Rotator));
            if (note.Combat is not null)
                yield return FloorObject.Of("combat", note.X, note.Y, null, ("mob", note.Combat));
            if (note.SpecialEvent)
                yield return FloorObject.Of("specialEvent", note.X, note.Y);
            if (note.Torches is not null && (note.Torches.Any(letter => !FloorOptions.SideLetters.Contains(letter)) || note.Torches.Distinct().Count() != note.Torches.Length))
                throw new InvalidDataException($"{file}: the note at ({note.X}, {note.Y}) has torches \"{note.Torches}\"; it may hold each of N, E, S and W once.");
            foreach (char letter in note.Torches ?? "")
                yield return FloorObject.Of("torch", note.X, note.Y, FloorOptions.SideOf(letter)!.Value);
        }

        foreach (DungeonWarp warp in Warps ?? [])
            yield return FloorObject.Of("warp", warp.From.X, warp.From.Y, null, ("to", warp.To));
        foreach (DungeonEdgeMark mark in Hidden ?? [])
            yield return FloorObject.Of("hiddenDoor", mark.X, mark.Y, mark.Side);
    }
}
