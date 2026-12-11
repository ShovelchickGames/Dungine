// 261211_code
// 261211_documentation

using Dungine.Data;

namespace Dungine.Rules;

/// <summary>The layer of a floor a tile belongs to.</summary>
internal enum FloorLayer
{
    /// <summary>What a cell is: the grid <c>layers.floor</c>.</summary>
    Floor,
    /// <summary>What is over a cell: the optional grid <c>layers.ceiling</c>.</summary>
    Ceiling,
    /// <summary>A wall, or an open edge, between cells: the grid <c>layers.edges</c>.</summary>
    Wall,
    /// <summary>A door between cells: the grid <c>layers.edges</c>.</summary>
    Door,
}

/// <summary>The kinds of value an object's property can hold.</summary>
internal enum FloorPropType
{
    /// <summary>Any text, which may be empty.</summary>
    String,
    /// <summary><c>true</c> or <c>false</c>.</summary>
    Bool,
    /// <summary>A whole number.</summary>
    Int,
    /// <summary>One of the texts listed under <c>values</c>.</summary>
    Enum,
    /// <summary>A cell of the floor: <c>{ "x": 1, "y": 2 }</c>.</summary>
    Point,
    /// <summary>One side of a cell: <c>{ "x": 1, "y": 2, "side": "W" }</c>.</summary>
    Edge,
}

/// <summary>Where an object is put.</summary>
internal enum FloorPlacement
{
    /// <summary>On a cell: it has an <c>x</c> and a <c>y</c>.</summary>
    Cell,
    /// <summary>On one side of a cell: it has an <c>x</c>, a <c>y</c> and a <c>side</c> (<c>N</c>, <c>E</c>, <c>S</c> or <c>W</c>).</summary>
    Side,
}

/// <summary>A tile as written in a registry file.</summary>
/// <param name="Id">The tile's stable id, such as <c>floor.dirt.a</c>.</param>
/// <param name="Layer">The layer the tile is drawn on.</param>
/// <param name="Glyph">The one character a floor's legend uses for the tile unless a floor says otherwise.</param>
/// <param name="Behaviour">
/// What the tile does: a <see cref="DungeonCell"/> name for a floor tile, a <see cref="DungeonEdge"/> name for a wall or door
/// tile, and nothing for a ceiling tile.
/// </param>
/// <param name="Texture">The name of the tile's picture in <c>DungeonCrawler/Asset</c>, or <see langword="null"/> for a flat colour.</param>
/// <param name="Style">The tile's place in its texture set (the first dirt floor is 0), or <see langword="null"/> for none.</param>
/// <param name="Door">For a two-way door, how it looks.</param>
internal sealed record RegistryTileEntry(
    string Id, FloorLayer Layer, string Glyph, string? Behaviour = null, string? Texture = null, int? Style = null,
    DungeonDoorStyle? Door = null);

/// <summary>One property an object type can have, as written in a registry file.</summary>
/// <param name="Type">The kind of value.</param>
/// <param name="Required">Whether every object of the type must have it.</param>
/// <param name="Values">For <see cref="FloorPropType.Enum"/>, the values allowed.</param>
internal sealed record RegistryPropEntry(FloorPropType Type, bool Required = false, string[]? Values = null);

/// <summary>An object type as written in a registry file.</summary>
/// <param name="Id">The type's stable id, such as <c>torch</c>.</param>
/// <param name="Placement">Whether it goes on a cell or on a side of one.</param>
/// <param name="Unique">Whether a cell (or a side of a cell) holds at most one object of the type.</param>
/// <param name="Props">The properties, by name. An object has no others.</param>
internal sealed record RegistryObjectEntry(
    string Id, FloorPlacement Placement, bool Unique = false, Dictionary<string, RegistryPropEntry>? Props = null);

/// <summary>A file of <c>DungeonCrawler/Registry</c>: it lists tiles, objects or both.</summary>
/// <param name="Tiles">The tiles it adds.</param>
/// <param name="Objects">The object types it adds.</param>
internal sealed record RegistryFile(RegistryTileEntry[]? Tiles = null, RegistryObjectEntry[]? Objects = null);

/// <summary>A tile of the registry, ready to use.</summary>
/// <param name="Id">The tile's id.</param>
/// <param name="Layer">The tile's layer.</param>
/// <param name="Glyph">The tile's usual character in a legend.</param>
/// <param name="Cell">What a floor tile is; <see cref="DungeonCell.Floor"/> for every other layer.</param>
/// <param name="Edge">What a wall or door tile is; <see cref="DungeonEdge.Open"/> for every other layer.</param>
/// <param name="Texture">The tile's picture, or <see langword="null"/>.</param>
/// <param name="Style">The tile's place in its texture set, or -1 for none.</param>
/// <param name="Door">How a two-way door looks; <see cref="DungeonDoorStyle.Arched"/> for any other tile.</param>
internal sealed record FloorTile(
    string Id, FloorLayer Layer, char Glyph, DungeonCell Cell, DungeonEdge Edge, string? Texture, int Style, DungeonDoorStyle Door)
{
    /// <summary>The set of characters a legend of this tile's layer draws on.</summary>
    public FloorGrid Grid => Layer switch { FloorLayer.Floor => FloorGrid.Floor, FloorLayer.Ceiling => FloorGrid.Ceiling, _ => FloorGrid.Edges };
}

/// <summary>An object type of the registry, ready to use.</summary>
/// <param name="Entry">The type as written.</param>
/// <param name="Order">Its place in the registry, which orders objects in a file.</param>
internal sealed record FloorObjectType(RegistryObjectEntry Entry, int Order)
{
    /// <summary>The type's id.</summary>
    public string Id => Entry.Id;
}

/// <summary>
/// Every tile and object type a floor can use, each with a stable string id, read from the files of
/// <c>DungeonCrawler/Registry</c>. A floor file names ids; the registry says what each does, so a new kind of wall, floor,
/// ceiling or item is a new line there.
/// </summary>
internal sealed class FloorRegistry
{
    /// <summary>The folder inside AppData that holds the registry files.</summary>
    public const string Folder = "Genre/DungeonCrawler/Registry";

    /// <summary>The id of an open edge.</summary>
    public const string OpenEdgeId = "edge.open";
    /// <summary>The id of a wall that has not been given a texture style yet.</summary>
    public const string PlainWallId = "wall.plain";
    /// <summary>The id of a plain open floor.</summary>
    public const string PlainFloorId = "floor.plain";
    /// <summary>The id of the ceiling tile that means no ceiling.</summary>
    public const string NoCeilingId = "ceiling.none";

    /// <summary>The registry beside the running game, read the first time <see cref="Default"/> is asked for.</summary>
    private static readonly Lazy<FloorRegistry> DefaultRegistry = new(() =>
    {
        using var data = new GameData(Path.Combine(AppContext.BaseDirectory, "AppData"));
        return Load(data);
    });

    private readonly Dictionary<string, FloorTile> _tiles = [];
    private readonly Dictionary<string, FloorObjectType> _objects = [];
    private readonly List<FloorTile> _ordered = [];

    /// <summary>Makes an empty registry, for <see cref="Load"/> to fill.</summary>
    private FloorRegistry()
    {
    }

    /// <summary>
    /// The registry beside the running game, for code that has no <see cref="GameData"/> at hand. The game itself passes the
    /// registry of its own data.
    /// </summary>
    public static FloorRegistry Default => DefaultRegistry.Value;

    /// <summary>Reads every file in the registry folder.</summary>
    /// <param name="data">The loader for the AppData files.</param>
    /// <returns>The registry.</returns>
    /// <exception cref="InvalidDataException">A file is wrong, an id is used twice, or a tile or object is incomplete.</exception>
    public static FloorRegistry Load(GameData data)
    {
        string folder = data.AssetPath(Folder);
        if (!Directory.Exists(folder))
            throw new InvalidDataException($"{Folder}: the folder of tile and object types is missing.");

        var registry = new FloorRegistry();
        foreach (string path in Directory.GetFiles(folder, "*.json").OrderBy(path => path, StringComparer.Ordinal))
        {
            string file = $"{Folder}/{Path.GetFileName(path)}";
            RegistryFile entries = data.Load<RegistryFile>(file);
            foreach (RegistryTileEntry tile in entries.Tiles ?? [])
                registry.Add(file, tile);
            foreach (RegistryObjectEntry type in entries.Objects ?? [])
                registry.Add(file, type);
        }

        registry.CheckComplete();
        return registry;
    }

    /// <summary>Every tile, in the order the files list them.</summary>
    public IReadOnlyList<FloorTile> Tiles => _ordered;

    /// <summary>Every object type, in the order the files list them.</summary>
    public IEnumerable<FloorObjectType> Objects => _objects.Values.OrderBy(type => type.Order);

    /// <summary>Finds a tile.</summary>
    /// <param name="id">The tile's id.</param>
    /// <returns>The tile, or <see langword="null"/> if there is none with that id.</returns>
    public FloorTile? FindTile(string id) => _tiles.GetValueOrDefault(id);

    /// <summary>Gets a tile that must be there.</summary>
    /// <param name="id">The tile's id.</param>
    /// <returns>The tile.</returns>
    /// <exception cref="InvalidDataException">There is no tile with that id.</exception>
    public FloorTile Tile(string id) => FindTile(id) ?? throw new InvalidDataException($"{Folder}: there is no tile \"{id}\".");

    /// <summary>Finds an object type.</summary>
    /// <param name="id">The type's id.</param>
    /// <returns>The type, or <see langword="null"/> if there is none with that id.</returns>
    public FloorObjectType? FindObject(string id) => _objects.GetValueOrDefault(id);

    /// <summary>Finds a tile of a layer by its usual character.</summary>
    /// <param name="grid">The grid whose legend is asked.</param>
    /// <param name="glyph">The character.</param>
    /// <returns>The first tile that has it, or <see langword="null"/> if none does.</returns>
    public FloorTile? FindByGlyph(FloorGrid grid, char glyph) => _ordered.FirstOrDefault(tile => tile.Grid == grid && tile.Glyph == glyph);

    /// <summary>The plain tile of a kind of cell: the first floor tile that is that kind.</summary>
    /// <param name="kind">The kind of cell.</param>
    /// <returns>The tile.</returns>
    public FloorTile CellTile(DungeonCell kind) =>
        _ordered.FirstOrDefault(tile => tile.Layer == FloorLayer.Floor && tile.Cell == kind)
        ?? throw new InvalidDataException($"{Folder}: no floor tile behaves as {kind}.");

    /// <summary>The open floor tiles drawn as dirt, in the order of their styles.</summary>
    public IReadOnlyList<FloorTile> DirtTiles => [.. _ordered.Where(tile => tile.Layer == FloorLayer.Floor && tile.Cell == DungeonCell.Floor && tile.Style >= 0).OrderBy(tile => tile.Style)];

    /// <summary>The textured ceiling tiles that can be used for a new floor.</summary>
    public IEnumerable<FloorTile> CeilingTiles =>
        _ordered.Where(tile => tile.Layer == FloorLayer.Ceiling && tile.Style >= 0 && !string.IsNullOrWhiteSpace(tile.Texture));

    /// <summary>The styled wall tiles, in the order of their styles.</summary>
    public IReadOnlyList<FloorTile> WallTiles => [.. _ordered.Where(tile => tile.Layer == FloorLayer.Wall && tile.Edge == DungeonEdge.Wall && tile.Style >= 0).OrderBy(tile => tile.Style)];

    /// <summary>The tile of a kind of edge that is not a two-way door.</summary>
    /// <param name="edge">The edge.</param>
    /// <returns>The tile: the open edge, the plain wall or the one-way door.</returns>
    public FloorTile EdgeTile(DungeonEdge edge) =>
        edge == DungeonEdge.Wall ? Tile(PlainWallId)
        : _ordered.FirstOrDefault(tile => tile.Layer is FloorLayer.Wall or FloorLayer.Door && tile.Edge == edge)
            ?? throw new InvalidDataException($"{Folder}: no tile behaves as {edge}.");

    /// <summary>The tile of a two-way door.</summary>
    /// <param name="style">How the door looks.</param>
    /// <returns>The tile.</returns>
    public FloorTile DoorTile(DungeonDoorStyle style) =>
        _ordered.FirstOrDefault(tile => tile.Layer == FloorLayer.Door && tile.Edge == DungeonEdge.Door && tile.Door == style)
        ?? throw new InvalidDataException($"{Folder}: no door tile looks {style}.");

    /// <summary>Adds a tile, checking its id, glyph and behaviour.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <param name="entry">The tile as written.</param>
    /// <exception cref="InvalidDataException">The tile is not valid, or its id or glyph is taken.</exception>
    private void Add(string file, RegistryTileEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.Id) || entry.Glyph.Length != 1 || entry.Glyph[0] == '+')
            throw new InvalidDataException($"{file}: tile \"{entry.Id}\" needs an id and a \"glyph\" of one character that is not '+'.");
        if (_tiles.ContainsKey(entry.Id) || _objects.ContainsKey(entry.Id))
            throw new InvalidDataException($"{file}: the id \"{entry.Id}\" is used twice.");

        (DungeonCell cell, DungeonEdge edge) = (DungeonCell.Floor, DungeonEdge.Open);
        bool good = entry.Layer switch
        {
            FloorLayer.Floor => Enum.TryParse(entry.Behaviour, out cell),
            FloorLayer.Wall or FloorLayer.Door => Enum.TryParse(entry.Behaviour, out edge),
            _ => entry.Behaviour is null,
        };
        if (!good || (entry.Layer == FloorLayer.Wall && edge is not (DungeonEdge.Open or DungeonEdge.Wall))
            || (entry.Layer == FloorLayer.Door && edge is DungeonEdge.Open or DungeonEdge.Wall))
            throw new InvalidDataException($"{file}: tile \"{entry.Id}\" has behaviour \"{entry.Behaviour}\", which a {entry.Layer.ToString().ToLowerInvariant()} tile cannot have.");

        var tile = new FloorTile(entry.Id, entry.Layer, entry.Glyph[0], cell, edge, entry.Texture, entry.Style ?? -1, entry.Door ?? DungeonDoorStyle.Arched);
        if (_ordered.Any(other => other.Grid == tile.Grid && other.Glyph == tile.Glyph))
            throw new InvalidDataException($"{file}: tile \"{entry.Id}\" uses the glyph '{tile.Glyph}', which another tile of its grid has.");

        _tiles[tile.Id] = tile;
        _ordered.Add(tile);
    }

    /// <summary>Adds an object type, checking its id and the values of its enum properties.</summary>
    /// <param name="file">The file named in an error.</param>
    /// <param name="entry">The object type as written.</param>
    /// <exception cref="InvalidDataException">The type is not valid, or its id is taken.</exception>
    private void Add(string file, RegistryObjectEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.Id))
            throw new InvalidDataException($"{file}: an object type needs an id.");
        if (_tiles.ContainsKey(entry.Id) || _objects.ContainsKey(entry.Id))
            throw new InvalidDataException($"{file}: the id \"{entry.Id}\" is used twice.");

        foreach ((string name, RegistryPropEntry prop) in entry.Props ?? [])
        {
            if (prop.Type == FloorPropType.Enum != (prop.Values is { Length: > 0 }))
                throw new InvalidDataException($"{file}: property \"{name}\" of \"{entry.Id}\" needs \"values\" exactly when its type is Enum.");
        }

        _objects[entry.Id] = new FloorObjectType(entry, _objects.Count);
    }

    /// <summary>Checks that the registry has the tiles the editor and the loader lean on; a registry without them is refused at once.</summary>
    /// <exception cref="InvalidDataException">A tile is missing.</exception>
    private void CheckComplete()
    {
        foreach (string id in new[] { OpenEdgeId, PlainWallId, PlainFloorId })
        {
            if (!_tiles.ContainsKey(id))
                throw new InvalidDataException($"{Folder}: the tile \"{id}\" is missing.");
        }

        foreach (DungeonCell kind in Enum.GetValues<DungeonCell>())
            _ = CellTile(kind);
        foreach (DungeonDoorStyle style in Enum.GetValues<DungeonDoorStyle>())
            _ = DoorTile(style);
        foreach (DungeonEdge edge in Enum.GetValues<DungeonEdge>().Where(edge => edge != DungeonEdge.Door))
            _ = EdgeTile(edge);
        if (DirtTiles.Count != FloorDocument.DirtStyleCount || WallTiles.Count != FloorDocument.WallStyleCount)
            throw new InvalidDataException($"{Folder}: there must be {FloorDocument.DirtStyleCount} dirt floor tiles and {FloorDocument.WallStyleCount} styled wall tiles, each with its own style.");
    }
}
