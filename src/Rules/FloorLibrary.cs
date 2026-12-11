// 261211_code
// 261211_documentation

using Dungine.Data;

namespace Dungine.Rules;

/// <summary>One floor file in the floors folder.</summary>
/// <param name="File">The file's path inside AppData.</param>
/// <param name="Number">The floor's number, or 0 if the file could not be read.</param>
/// <param name="Name">The floor's name, or the file's name if the file could not be read.</param>
internal sealed record FloorEntry(string File, int Number, string Name);

/// <summary>
/// The floors in a folder, in order of their numbers: listing them, inserting a blank floor below one and removing one.
/// Inserting and removing renumber the floors after it (their files become <c>Floor&lt;NN&gt;.json</c> for the new
/// number), so the numbers stay 1, 2, 3 and so on.
/// </summary>
internal static class FloorLibrary
{
    /// <summary>The name of the file for a floor number.</summary>
    /// <param name="number">The floor's number.</param>
    /// <returns>The file's name, such as <c>Floor03.json</c>.</returns>
    public static string FileName(int number) => $"Floor{number:00}.json";

    /// <summary>The name a floor is given until it is renamed.</summary>
    /// <param name="number">The floor's number.</param>
    /// <returns>The name, such as <c>Floor 3</c>.</returns>
    public static string DefaultName(int number) => $"Floor {number}";

    /// <summary>Lists the floor files in a folder.</summary>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="folder">The folder inside AppData.</param>
    /// <returns>The floors from the lowest number up; files that cannot be read come last.</returns>
    public static List<FloorEntry> List(GameData data, string folder)
    {
        string directory = data.AssetPath(folder);
        var entries = new List<FloorEntry>();
        if (!Directory.Exists(directory))
            return entries;

        foreach (string path in Directory.GetFiles(directory, "*.json"))
        {
            string name = Path.GetFileName(path);
            string file = $"{folder}/{name}";
            try
            {
                FloorDocument floor = data.LoadFloor(file);
                entries.Add(new FloorEntry(file, floor.Floor, floor.Name));
            }
            catch (InvalidDataException)
            {
                entries.Add(new FloorEntry(file, 0, Path.GetFileNameWithoutExtension(name)));
            }
        }

        return [.. entries.OrderBy(entry => entry.Number == 0 ? int.MaxValue : entry.Number)
            .ThenBy(entry => entry.File, StringComparer.Ordinal)];
    }

    /// <summary>Makes a blank floor: open cells, each with randomly chosen dirt and rock ceiling textures, inside a wall all the way round, with the party at the lower left facing north.</summary>
    /// <param name="number">The floor's number.</param>
    /// <param name="name">The floor's name.</param>
    /// <param name="width">The number of cells across.</param>
    /// <param name="height">The number of cells down.</param>
    /// <param name="registry">The registry that says what the floor's ids do; the one beside the game if none is given.</param>
    /// <returns>The floor, including a ceiling layer when the registry supplies styled ceilings.</returns>
    public static FloorDocument Blank(int number, string name, int width, int height, FloorRegistry? registry = null)
    {
        registry ??= FloorRegistry.Default;
        var legend = new FloorLegend();
        char plain = legend.CharFor(registry.Tile(FloorRegistry.PlainFloorId));
        char wall = legend.CharFor(registry.Tile(FloorRegistry.PlainWallId)), open = legend.CharFor(registry.Tile(FloorRegistry.OpenEdgeId));
        string[] cells = [.. Enumerable.Repeat(new string(plain, width), height)];
        char[] ceilingStyles = [.. registry.CeilingTiles.Select(legend.CharFor)];
        string[]? ceilings = null;
        if (ceilingStyles.Length > 0)
        {
            ceilings = new string[height];
            for (int row = 0; row < height; row++)
            {
                var line = new char[width];
                for (int column = 0; column < width; column++)
                    line[column] = ceilingStyles[Random.Shared.Next(ceilingStyles.Length)];
                ceilings[row] = new string(line);
            }
        }

        string[] edges = new string[2 * height + 1];
        for (int row = 0; row < edges.Length; row++)
        {
            var line = new char[2 * width + 1];
            for (int column = 0; column < line.Length; column++)
            {
                bool edgeRow = row % 2 == 0, edgeColumn = column % 2 == 0;
                line[column] = edgeRow && edgeColumn ? FloorDocument.Corner
                    : edgeRow ? (row == 0 || row == edges.Length - 1 ? wall : open)
                    : edgeColumn ? (column == 0 || column == line.Length - 1 ? wall : open)
                    : FloorDocument.CellPlace;
            }

            edges[row] = new string(line);
        }

        return new FloorDocument(number, name, "", new DungeonStart(0, height - 1, Facing.North), width, height, legend,
            new FloorLayers(cells, ceilings, edges), []).WithDirtFloor(registry);
    }

    /// <summary>
    /// Writes a blank floor 1 (see <see cref="Blank"/>) if the file asked for is floor 1's and it is not there, making
    /// its folder if need be. A file that is there is left as it is, and so is any other floor's name.
    /// </summary>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="file">The floor file inside AppData that is about to be played.</param>
    /// <param name="blank">The name and size of the blank floor.</param>
    /// <exception cref="IOException">The file cannot be written.</exception>
    public static void EnsureFirst(GameData data, string file, BlankFloorSettings blank)
    {
        string path = data.AssetPath(file);
        if (Path.GetFileName(path) != FileName(1) || File.Exists(path))
            return;

        data.WriteText(file, Blank(1, blank.Name, blank.Width, blank.Height, data.FloorRegistry).WithWallStyles(data.FloorRegistry).ToJson());
    }

    /// <summary>
    /// Inserts a blank floor below a floor: it takes the next number, and every floor after it moves down one. To insert
    /// above a floor, give the number before it.
    /// </summary>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="folder">The folder inside AppData.</param>
    /// <param name="after">The number of the floor to insert below; 0 to insert at the top.</param>
    /// <param name="width">The new floor's number of cells across.</param>
    /// <param name="height">The new floor's number of cells down.</param>
    /// <param name="limits">The most cells across or down, and the highest floor number.</param>
    /// <returns>The new floor.</returns>
    /// <exception cref="IOException">A file cannot be written, or a file already has the name a floor would be moved to.</exception>
    /// <exception cref="InvalidDataException">A floor file cannot be read, the size is out of range, or there is no number left for another floor.</exception>
    public static FloorEntry Insert(GameData data, string folder, int after, int width, int height, DungeonLimits limits)
    {
        if (width < 1 || height < 1 || width > limits.MaxFloorSize || height > limits.MaxFloorSize)
            throw new InvalidDataException($"A floor is from 1 to {limits.MaxFloorSize} cells across and down, not {width} by {height}.");

        List<FloorEntry> entries = List(data, folder);
        if (!HasRoom(entries, limits.MaxFloorNumber))
            throw new InvalidDataException($"{folder} already has a floor {limits.MaxFloorNumber}, the highest there can be.");

        foreach (FloorEntry entry in entries.Where(entry => entry.Number > after).OrderByDescending(entry => entry.Number))
            Move(data, folder, entry, entry.Number + 1);

        int number = after + 1;
        FloorDocument blank = Blank(number, DefaultName(number), width, height, data.FloorRegistry);
        string file = $"{folder}/{FileName(number)}";
        if (File.Exists(data.AssetPath(file)))
            throw new IOException($"{file} is already there.");

        data.WriteText(file, blank.WithWallStyles(data.FloorRegistry).ToJson());
        return new FloorEntry(file, number, blank.Name);
    }

    /// <summary>Says whether another floor can be inserted without a floor number going past the highest there can be.</summary>
    /// <param name="floors">The floors there are.</param>
    /// <param name="maxNumber">The highest floor number.</param>
    /// <returns><see langword="true"/> if there is a number left.</returns>
    public static bool HasRoom(IEnumerable<FloorEntry> floors, int maxNumber) => floors.All(floor => floor.Number < maxNumber);

    /// <summary>Removes a floor: its file is deleted, and every floor after it moves up one.</summary>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="folder">The folder inside AppData.</param>
    /// <param name="number">The number of the floor to remove.</param>
    /// <exception cref="IOException">A file cannot be written or deleted, or a file already has the name a floor would be moved to.</exception>
    /// <exception cref="InvalidDataException">A floor file cannot be read, or there is no floor with that number.</exception>
    public static void Remove(GameData data, string folder, int number)
    {
        List<FloorEntry> entries = List(data, folder);
        FloorEntry gone = entries.FirstOrDefault(entry => entry.Number == number)
            ?? throw new InvalidDataException($"{folder} has no floor {number}.");
        File.Delete(data.AssetPath(gone.File));
        foreach (FloorEntry entry in entries.Where(entry => entry.Number > number).OrderBy(entry => entry.Number))
            Move(data, folder, entry, entry.Number - 1);
    }

    /// <summary>Where a floor's number ends up after a floor is inserted below another.</summary>
    /// <param name="number">The floor's number before.</param>
    /// <param name="after">The number of the floor the new one went below.</param>
    /// <returns>The number now.</returns>
    public static int AfterInsert(int number, int after) => number > after ? number + 1 : number;

    /// <summary>Where a floor's number ends up after a floor is removed.</summary>
    /// <param name="number">The floor's number before.</param>
    /// <param name="removed">The number of the floor removed.</param>
    /// <returns>The number now, or <see langword="null"/> if it is the floor that was removed.</returns>
    public static int? AfterRemove(int number, int removed) =>
        number == removed ? null : number > removed ? number - 1 : number;

    /// <summary>
    /// Writes a floor under its new number and deletes the old file. A name that was the default for its old number follows
    /// it.
    /// </summary>
    /// <param name="data">The game's data.</param>
    /// <param name="folder">The folder of the floors.</param>
    /// <param name="entry">The floor.</param>
    /// <param name="number">The floor's new number.</param>
    /// <exception cref="IOException">Another file already has the new number.</exception>
    private static void Move(GameData data, string folder, FloorEntry entry, int number)
    {
        FloorDocument floor = data.LoadFloor(entry.File);
        string name = floor.Name == DefaultName(floor.Floor) ? DefaultName(number) : floor.Name;
        string target = $"{folder}/{FileName(number)}";
        bool same = string.Equals(Path.GetFullPath(data.AssetPath(target)), Path.GetFullPath(data.AssetPath(entry.File)), StringComparison.Ordinal);
        if (!same && File.Exists(data.AssetPath(target)))
            throw new IOException($"{target} is already there.");

        data.WriteText(target, (floor with { Floor = number, Name = name }).ToJson());
        if (!same)
            File.Delete(data.AssetPath(entry.File));
    }
}
