// 261211_code
// 261211_documentation

using Dungine.Data;

namespace Dungine.Rules;

/// <summary>Checking a floor against the registry.</summary>
internal sealed partial record FloorDocument
{
    /// <summary>Checks the floor and reads it.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <param name="limits">The most cells across or down and the highest floor number; <see langword="null"/> for no limit.</param>
    /// <param name="registry">The registry; the one beside the game if none is given.</param>
    /// <returns>The floor.</returns>
    /// <exception cref="InvalidDataException">
    /// The size or the grids' shape is wrong, a character is not in its legend, a legend id is not a tile of its layer, a corner
    /// is not <c>+</c>, the floor's outer edge is open, an edge beside a rock cell is not a wall, the start is in rock, or an
    /// object is not in the registry, is in the wrong place, or does not match the properties of its type.
    /// </exception>
    public DungeonFloor Validate(string file, DungeonLimits? limits = null, FloorRegistry? registry = null)
    {
        registry ??= FloorRegistry.Default;
        if (Floor < 1 || string.IsNullOrWhiteSpace(Name))
            throw new InvalidDataException($"{file}: a floor needs a \"floor\" number from 1 and a \"name\".");
        if (Floor > limits?.MaxFloorNumber)
            throw new InvalidDataException($"{file}: the floor is number {Floor}; the highest is {limits.MaxFloorNumber}.");
        if (Width < 1 || Height < 1)
            throw new InvalidDataException($"{file}: \"width\" and \"height\" must be at least 1.");
        if (Width > limits?.MaxFloorSize || Height > limits?.MaxFloorSize)
            throw new InvalidDataException($"{file}: the floor is {Width} by {Height} cells; the most is {limits.MaxFloorSize} by {limits.MaxFloorSize}.");

        CheckLegend(file, registry, FloorGrid.Floor, FloorLayer.Floor);
        CheckLegend(file, registry, FloorGrid.Ceiling, FloorLayer.Ceiling);
        CheckLegend(file, registry, FloorGrid.Edges, FloorLayer.Wall, FloorLayer.Door);
        CheckCells(file, "floor", Layers.Floor, Legend.Floor);
        if (Layers.Ceiling is not null)
            CheckCells(file, "ceiling", Layers.Ceiling, Legend.Ceiling);
        CheckEdges(file, registry);

        var floor = new DungeonFloor(this, registry);
        CheckRock(file, floor);
        if (floor.CellAt(Start.X, Start.Y) == DungeonCell.Rock)
            throw new InvalidDataException($"{file}: \"start\" ({Start.X}, {Start.Y}) is not on the floor, or is solid rock.");

        CheckObjects(file, registry, floor);
        return floor;
    }

    /// <summary>Checks that every id of a grid's legend is a tile of one of the grid's layers, and that the edges do not use the corner.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <param name="registry">The registry.</param>
    /// <param name="grid">The grid.</param>
    /// <param name="layers">The layers whose tiles the grid may hold.</param>
    private void CheckLegend(string file, FloorRegistry registry, FloorGrid grid, params FloorLayer[] layers)
    {
        string name = grid.ToString().ToLowerInvariant();
        foreach ((char character, string id) in Legend.Of(grid))
        {
            FloorTile? tile = registry.FindTile(id);
            if (tile is null || !layers.Contains(tile.Layer))
                throw new InvalidDataException($"{file}: the \"{name}\" legend maps '{character}' to \"{id}\", which is not a {name} tile of the registry.");
            if (grid == FloorGrid.Edges && character is FloorDocument.Corner)
                throw new InvalidDataException($"{file}: the \"edges\" legend uses '{FloorDocument.Corner}', which is the corner.");
        }
    }

    /// <summary>Checks that a grid of cells is the floor's size and holds only characters of its legend.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <param name="layer">The grid's name, which an error names.</param>
    /// <param name="rows">The grid's rows.</param>
    /// <param name="legend">The grid's legend.</param>
    private void CheckCells(string file, string layer, string[] rows, Dictionary<char, string> legend)
    {
        if (rows.Length != Height)
            throw new InvalidDataException($"{file}: \"{layer}\" has {rows.Length} rows; a floor {Height} cells high needs {Height}.");
        for (int row = 0; row < rows.Length; row++)
        {
            if (rows[row].Length != Width)
                throw new InvalidDataException($"{file}: {layer} row {row} is {rows[row].Length} characters long; a floor {Width} cells wide needs {Width}.");
            for (int column = 0; column < rows[row].Length; column++)
            {
                if (!legend.ContainsKey(rows[row][column]))
                    throw new InvalidDataException($"{file}: {layer} row {row}, character {column} holds '{rows[row][column]}', which is not in the legend.");
            }
        }
    }

    /// <summary>Checks the edges grid: its size, its corners and cells' places, its legend, and that the outer rim is closed.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <param name="registry">The registry.</param>
    private void CheckEdges(string file, FloorRegistry registry)
    {
        string[] edges = Layers.Edges;
        if (edges.Length != 2 * Height + 1)
            throw new InvalidDataException($"{file}: \"edges\" has {edges.Length} rows; a floor {Height} cells high needs {2 * Height + 1}.");

        for (int row = 0; row < edges.Length; row++)
        {
            if (edges[row].Length != 2 * Width + 1)
                throw new InvalidDataException($"{file}: edges row {row} is {edges[row].Length} characters long; a floor {Width} cells wide needs {2 * Width + 1}.");
            for (int column = 0; column < edges[row].Length; column++)
            {
                char c = edges[row][column];
                bool corner = row % 2 == 0 && column % 2 == 0, cell = row % 2 == 1 && column % 2 == 1;
                if (corner ? c != Corner : cell ? c != CellPlace : !Legend.Edges.ContainsKey(c))
                {
                    string kind = corner ? $"a corner, which must be '{Corner}'" : cell ? "a cell's place, which must be a space" : "an edge in the legend";
                    throw new InvalidDataException($"{file}: edges row {row}, character {column} holds '{c}', which is not {kind}.");
                }

                bool outer = row == 0 || column == 0 || row == edges.Length - 1 || column == edges[row].Length - 1;
                if (outer && !corner && !cell && registry.Tile(Legend.Edges[c]).Edge == DungeonEdge.Open)
                    throw new InvalidDataException($"{file}: edges row {row}, character {column} leaves the floor's outer edge open.");
            }
        }
    }

    /// <summary>Checks that every side of a rock cell is a wall.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <param name="floor">The floor as read.</param>
    private void CheckRock(string file, DungeonFloor floor)
    {
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                if (floor.CellAt(x, y) != DungeonCell.Rock)
                    continue;
                foreach (Facing side in Enum.GetValues<Facing>())
                {
                    if (floor.EdgeToward(x, y, side) != DungeonEdge.Wall)
                        throw new InvalidDataException($"{file}: the {side} edge of the rock at ({x}, {y}) must be a wall.");
                }
            }
        }
    }

    /// <summary>
    /// Checks that every object is of a type in the registry, in a place its placement allows, with exactly the properties
    /// its type lists.
    /// </summary>
    /// <param name="file">The file named in an error.</param>
    /// <param name="registry">The registry.</param>
    /// <param name="floor">The floor as read.</param>
    private void CheckObjects(string file, FloorRegistry registry, DungeonFloor floor)
    {
        var seen = new HashSet<(string, int, int, Facing?)>();
        foreach (FloorObject item in Objects)
        {
            FloorObjectType type = registry.FindObject(item.Id)
                ?? throw new InvalidDataException($"{file}: the object \"{item.Id}\" at ({item.X}, {item.Y}) is not in the registry.");
            string where = $"the {item.Id} at ({item.X}, {item.Y})";
            if (!InFloor(item.X, item.Y))
                throw new InvalidDataException($"{file}: {where} is off the floor.");
            if (type.Entry.Placement == FloorPlacement.Side != (item.Side is not null))
                throw new InvalidDataException($"{file}: {where} {(item.Side is null ? "needs a side" : "must not have a side")}.");
            if (type.Entry.Unique && !seen.Add((item.Id, item.X, item.Y, item.Side)))
                throw new InvalidDataException($"{file}: {where} is there twice{(item.Side is { } side ? $" on the {side} side" : "")}; a cell holds one.");

            CheckProps(file, where, type.Entry, item);
            CheckObject(file, registry, where, item, floor);
        }
    }

    /// <summary>Checks that an object has the properties its type needs, none it does not have, and each of the right kind.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <param name="where">The object and its cell, as an error names them.</param>
    /// <param name="type">The object's type.</param>
    /// <param name="item">The object.</param>
    private void CheckProps(string file, string where, RegistryObjectEntry type, FloorObject item)
    {
        foreach (string name in item.Props?.Keys ?? [])
        {
            if (type.Props?.ContainsKey(name) != true)
                throw new InvalidDataException($"{file}: {where} has \"{name}\", which a {type.Id} does not have.");
        }

        foreach ((string name, RegistryPropEntry prop) in type.Props ?? [])
        {
            if (item.Props?.TryGetValue(name, out object? value) != true)
            {
                if (prop.Required)
                    throw new InvalidDataException($"{file}: {where} needs \"{name}\".");
                continue;
            }

            bool right = prop.Type switch
            {
                FloorPropType.String => value is string,
                FloorPropType.Bool => value is bool,
                FloorPropType.Int => value is int,
                FloorPropType.Enum => value is string choice && prop.Values!.Contains(choice),
                FloorPropType.Point => value is DungeonPoint point && InFloor(point.X, point.Y),
                _ => value is DungeonEdgeMark mark && EdgeInFloor(mark),
            };
            if (!right)
            {
                string expected = prop.Type switch
                {
                    FloorPropType.Enum => $"one of {string.Join(", ", prop.Values!)}",
                    FloorPropType.Point => "a cell on the floor",
                    FloorPropType.Edge => "a side of a cell on the floor",
                    _ => prop.Type.ToString().ToLowerInvariant(),
                };
                throw new InvalidDataException($"{file}: {where} has \"{name}\" {FormatValue(value!)}; it must be {expected}.");
            }
        }
    }

    /// <summary>Checks what an object of a particular type needs beyond its properties' kinds, such as a door for a key.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <param name="registry">The registry.</param>
    /// <param name="where">The object and its cell, as an error names them.</param>
    /// <param name="item">The object.</param>
    /// <param name="floor">The floor as read.</param>
    private void CheckObject(string file, FloorRegistry registry, string where, FloorObject item, DungeonFloor floor)
    {
        switch (item.Id)
        {
            case "warp":
                DungeonPoint to = item.Get<DungeonPoint>("to");
                if (item.Cell == to)
                    throw new InvalidDataException($"{file}: a warp joins ({to.X}, {to.Y}) to itself.");
                foreach (DungeonPoint end in new[] { item.Cell, to })
                {
                    if (floor.CellAt(end.X, end.Y) == DungeonCell.Rock)
                        throw new InvalidDataException($"{file}: a warp names ({end.X}, {end.Y}), which is solid rock.");
                }

                break;
            case "key":
                DungeonEdgeMark door = item.Get<DungeonEdgeMark>("opens");
                if (floor.CellAt(item.X, item.Y) != DungeonCell.Key)
                    throw new InvalidDataException($"{file}: {where} opens a door, but the cell is not a key.");
                if (!IsDoor(door, registry))
                    throw new InvalidDataException($"{file}: {where} opens ({door.X}, {door.Y}), {door.Side} side, which is not a door in \"edges\".");
                break;
            case "doorDetails":
                if (!IsDoor(DungeonEdgeMark.Of(item.X, item.Y, item.Side!.Value), registry))
                    throw new InvalidDataException($"{file}: {where} needs a door on that side.");
                if (item.Get<string>("ink") is { } ink && !DoorDetails.TryInk(ink, out _))
                    throw new InvalidDataException($"{file}: {where} needs a six-digit hex ink color.");
                if (item.Get<string>("opens") is { } opens && !DoorDetails.IsOpens(opens))
                    throw new InvalidDataException($"{file}: {where} must open \"inward\" or \"outward\".");
                break;
            case "hiddenDoor":
                if (!IsDoor(DungeonEdgeMark.Of(item.X, item.Y, item.Side!.Value), registry))
                    throw new InvalidDataException($"{file}: the hidden door at ({item.X}, {item.Y}), {item.Side} side, is not a door in \"edges\".");
                break;
        }
    }

    /// <summary>Says whether a cell is on the floor.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns><see langword="true"/> if it is.</returns>
    private bool InFloor(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

    /// <summary>
    /// Says whether an edge is on the floor. An edge is named by the cell it is north or west of: the rim to the south and the
    /// east are named by a cell one past the floor.
    /// </summary>
    /// <param name="mark">The edge.</param>
    /// <returns><see langword="true"/> if it is.</returns>
    private bool EdgeInFloor(DungeonEdgeMark mark)
    {
        bool north = mark.Side == Facing.North;
        return (north || mark.Side == Facing.West) && mark.X >= 0 && mark.Y >= 0 && mark.X <= Width - (north ? 1 : 0) && mark.Y <= Height - (north ? 0 : 1);
    }

    /// <summary>Says whether an edge holds a door in the edges grid.</summary>
    /// <param name="mark">The edge.</param>
    /// <param name="registry">The registry.</param>
    /// <returns><see langword="true"/> if the edge is on the floor and its tile is of the door layer.</returns>
    private bool IsDoor(DungeonEdgeMark mark, FloorRegistry registry)
    {
        if (!EdgeInFloor(mark))
            return false;

        char edge = mark.Side == Facing.North ? Layers.Edges[2 * mark.Y][2 * mark.X + 1] : Layers.Edges[2 * mark.Y + 1][2 * mark.X];
        return registry.FindTile(Legend.Edges[edge]) is { Layer: FloorLayer.Door };
    }

    /// <summary>Writes a property's value as an error shows it.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    private static string FormatValue(object value) => value switch
    {
        string words => $"\"{words}\"",
        DungeonPoint point => $"({point.X}, {point.Y})",
        DungeonEdgeMark mark => $"({mark.X}, {mark.Y}, {mark.Side})",
        _ => value.ToString() ?? "",
    };
}
