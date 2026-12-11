// 261211_code
// 261211_documentation

namespace Dungine.Rules;

/// <summary>An edge between two cells, or at the floor's outer rim, named by the cell it lies north or west of.</summary>
/// <param name="X">The column of the cell the edge is north or west of; a floor's width counts the rim to the east.</param>
/// <param name="Y">The row of that cell; a floor's height counts the rim to the south.</param>
/// <param name="Side">Either <see cref="Facing.North"/> or <see cref="Facing.West"/>.</param>
internal readonly record struct DungeonEdgeMark(int X, int Y, Facing Side)
{
    /// <summary>Names the edge on one side of a cell: a cell's south edge is the next cell's north edge, and its east edge the next cell's west edge.</summary>
    /// <param name="x">The cell's column.</param>
    /// <param name="y">The cell's row.</param>
    /// <param name="side">Any side of the cell.</param>
    /// <returns>The edge, named by a <see cref="Facing.North"/> or <see cref="Facing.West"/> side.</returns>
    public static DungeonEdgeMark Of(int x, int y, Facing side) => side switch
    {
        Facing.South => new DungeonEdgeMark(x, y + 1, Facing.North),
        Facing.East => new DungeonEdgeMark(x + 1, y, Facing.West),
        _ => new DungeonEdgeMark(x, y, side),
    };

    /// <summary>
    /// For a mark that names a door's face (a side as seen from one cell, not named by <see cref="Of"/>), gives the face of
    /// the same door seen from the cell beyond it.
    /// </summary>
    /// <returns>The face seen from the other side.</returns>
    public DungeonEdgeMark FaceBeyond()
    {
        (int x, int y) = new DungeonPosition(X, Y, Side).Relative(1, 0);
        return new DungeonEdgeMark(x, y, Facings.Turned(Side, 2));
    }
}

/// <summary>What a designer has set on one cell, kept while the floor is edited.</summary>
internal sealed class CellMarks
{
    /// <summary>Whether the cell has a magic seal.</summary>
    public bool MagicSeal { get; set; }

    /// <summary>The words shown on arrival, or <see langword="null"/> for none; an empty string is a message not yet typed.</summary>
    public string? Message { get; set; }

    /// <summary>The designer's note, or <see langword="null"/>.</summary>
    public string? Comment { get; set; }

    /// <summary>The door a key cell opens, or <see langword="null"/>.</summary>
    public DungeonEdgeMark? KeyDoor { get; set; }

    /// <summary><c>CW</c> or <c>CCW</c> on a turn table, or <see langword="null"/>.</summary>
    public string? Rotator { get; set; }

    /// <summary>The mob's folder name or <c>Random</c>, or <see langword="null"/> for no combat.</summary>
    public string? Combat { get; set; }

    /// <summary>Whether a special event happens.</summary>
    public bool SpecialEvent { get; set; }

    /// <summary>The other end of the cell's teleporter, or <see langword="null"/> for none. The other end points back here.</summary>
    public DungeonPoint? Partner { get; set; }

    /// <summary>The sides that have a torch on the wall, as letters in the order <c>NESW</c>; empty for none.</summary>
    public string Torches { get; set; } = "";

    /// <summary>Whether nothing is set, so the cell needs no entry.</summary>
    public bool IsEmpty => !MagicSeal && Message is null && Comment is null && KeyDoor is null && Rotator is null
        && Combat is null && !SpecialEvent && Partner is null && Torches.Length == 0;
}

/// <summary>The names of the options the Dungeon Crawler Map Editor offers for a cell, as <see cref="FloorEditor"/> knows them.</summary>
internal static class FloorOptions
{
    /// <summary>A visible two-way door; add <c>:N</c>, <c>:E</c>, <c>:S</c> or <c>:W</c>.</summary>
    public const string VisibleDoor = "door";
    /// <summary>A hidden two-way door; add a side.</summary>
    public const string HiddenDoor = "hdoor";
    /// <summary>A visible one-way door that opens the way of its side; add a side.</summary>
    public const string VisibleOneWay = "oneway";
    /// <summary>A hidden one-way door; add a side.</summary>
    public const string HiddenOneWay = "honeway";
    /// <summary>A stair up.</summary>
    public const string StairsUp = "stairs:up";
    /// <summary>A stair down.</summary>
    public const string StairsDown = "stairs:down";
    /// <summary>A dark floor.</summary>
    public const string Darkness = "dark";
    /// <summary>A magic seal.</summary>
    public const string MagicSeal = "seal";
    /// <summary>A cell no one can enter.</summary>
    public const string Inaccessible = "rock";
    /// <summary>A pit.</summary>
    public const string Pit = "pit";
    /// <summary>A chute.</summary>
    public const string Chute = "chute";
    /// <summary>A turn table that spins clockwise.</summary>
    public const string RotatorClockwise = "rot:cw";
    /// <summary>A turn table that spins counter-clockwise.</summary>
    public const string RotatorCounterClockwise = "rot:ccw";
    /// <summary>A message, with a text.</summary>
    public const string Message = "message";
    /// <summary>A comment, with a text.</summary>
    public const string Comment = "comment";
    /// <summary>A key, linked to the door it opens with <see cref="FloorEditor.LinkKey"/>.</summary>
    public const string Key = "key";
    /// <summary>A chest: placed and removed with a click, with nothing in it yet.</summary>
    public const string Chest = "chest";
    /// <summary>A combat, with a mob picked from a list.</summary>
    public const string Combat = "combat";
    /// <summary>The choice a combat starts with: a mob picked at random when the party meets it.</summary>
    public const string RandomMob = "Random";
    /// <summary>A special event.</summary>
    public const string SpecialEvent = "event";
    /// <summary>A teleporter: on when the cell is joined to another cell. It is joined with <see cref="FloorEditor.Pair"/> and cut with a toggle.</summary>
    public const string Teleporter = "tp";
    /// <summary>The entrance, where the party starts. A floor has one: setting it on a cell moves it there.</summary>
    public const string Entrance = "entrance";
    /// <summary>An exit, back to the town.</summary>
    public const string Exit = "exit";

    /// <summary>The options that have a text beside them, which can be typed only while the option is on.</summary>
    public static readonly string[] WithText = [Message, Comment];

    /// <summary>The options that have a list to pick from beside them, which can be picked from only while the option is on.</summary>
    public static readonly string[] WithChoice = [Combat];

    /// <summary>The letters that name the sides in options and floor files, in the order of <see cref="Facing"/>.</summary>
    public const string SideLetters = "NESW";

    /// <summary>A light source: a torch on the wall of a side; add <c>:N</c>, <c>:E</c>, <c>:S</c> or <c>:W</c>. Any of the sides can be on together.</summary>
    public const string LightSource = "light";

    /// <summary>Finds the side a light-source option names.</summary>
    /// <param name="option">An option name.</param>
    /// <returns>The side, or <see langword="null"/> if the option is not <c>light:N</c>, <c>light:E</c>, <c>light:S</c> or <c>light:W</c>.</returns>
    public static Facing? TorchSide(string option)
    {
        string[] parts = option.Split(':');
        return parts.Length != 2 || parts[0] != LightSource || parts[1].Length != 1 ? null : SideOf(parts[1][0]);
    }

    /// <summary>Turns a side's torch on or off in a set of torches.</summary>
    /// <param name="torches">The sides that have one now, as letters.</param>
    /// <param name="side">The side to flip.</param>
    /// <returns>The new set, in the order <c>NESW</c>.</returns>
    public static string FlipTorch(string torches, Facing side) =>
        new([.. SideLetters.Where(letter => torches.Contains(letter) != (letter == Letter(side)))]);

    /// <summary>The letter that names a side in a door option.</summary>
    /// <param name="side">The side.</param>
    /// <returns><c>N</c>, <c>E</c>, <c>S</c> or <c>W</c>.</returns>
    public static char Letter(Facing side) => SideLetters[(int)side];

    /// <summary>Finds the side a letter names.</summary>
    /// <param name="letter">A letter, such as <c>N</c>.</param>
    /// <returns>The side, or <see langword="null"/> if the letter is not <c>N</c>, <c>E</c>, <c>S</c> or <c>W</c>.</returns>
    public static Facing? SideOf(char letter)
    {
        int index = SideLetters.IndexOf(letter);
        return index < 0 ? null : (Facing)index;
    }

    /// <summary>Makes the name of a door option for a side.</summary>
    /// <param name="kind">One of the door option names.</param>
    /// <param name="side">The side.</param>
    /// <returns>The option, such as <c>door:N</c>.</returns>
    public static string ForSide(string kind, Facing side) => $"{kind}:{Letter(side)}";
}

/// <summary>
/// A dungeon floor being edited: its grids, hidden doors and the objects on its cells, which can be changed one option at
/// a time and written back as a floor file. It needs nothing but the data, so it is tested without a screen. Objects the
/// options do not cover (a sign, say) are kept as they are.
/// </summary>
internal sealed class FloorEditor
{
    /// <summary>The steps from a cell to its four neighbours, east, west, south and north, in the order a fill visits them.</summary>
    private static readonly (int X, int Y)[] NeighbourSteps = [(1, 0), (-1, 0), (0, 1), (0, -1)];

    private readonly FloorRegistry _registry;
    private readonly char[][] _floor;
    private char[][]? _ceiling;
    private readonly char[][] _edges;
    private readonly HashSet<DungeonEdgeMark> _hidden = [];
    private readonly Dictionary<DungeonEdgeMark, DoorDetails> _doorDetails = [];
    private readonly Dictionary<(int X, int Y), CellMarks> _marks = [];
    private readonly List<FloorObject> _kept = [];
    private readonly FloorDocument _source;
    private FloorLegend _legend;
    private DungeonStart _start;

    /// <summary>Takes a floor apart into grids and marks that can be edited.</summary>
    /// <param name="source">The floor as read.</param>
    /// <param name="registry">The registry that says what the tiles and objects are.</param>
    private FloorEditor(FloorDocument source, FloorRegistry registry)
    {
        _source = source;
        _registry = registry;
        _start = source.Start;
        _legend = source.Legend.Copy();
        _floor = [.. source.Layers.Floor.Select(row => row.ToCharArray())];
        _ceiling = source.Layers.Ceiling?.Select(row => row.ToCharArray()).ToArray();
        _edges = [.. source.Layers.Edges.Select(row => row.ToCharArray())];
        var warps = new List<(DungeonPoint From, DungeonPoint To)>();
        foreach (FloorObject item in source.Objects)
        {
            switch (item.Id)
            {
                case "magicSeal": MarksFor(item.X, item.Y).MagicSeal = true; break;
                case "message": MarksFor(item.X, item.Y).Message = item.Get<string>("text"); break;
                case "comment": MarksFor(item.X, item.Y).Comment = item.Get<string>("text"); break;
                case "key": MarksFor(item.X, item.Y).KeyDoor = item.Get<DungeonEdgeMark>("opens"); break;
                case "rotator": MarksFor(item.X, item.Y).Rotator = item.Get<string>("direction"); break;
                case "combat": MarksFor(item.X, item.Y).Combat = item.Get<string>("mob"); break;
                case "specialEvent": MarksFor(item.X, item.Y).SpecialEvent = true; break;
                case "torch": MarksFor(item.X, item.Y).Torches = AddTorch(MarksFor(item.X, item.Y).Torches, item.Side!.Value); break;
                case "doorDetails": _doorDetails[new(item.X, item.Y, item.Side!.Value)] = DoorDetails.From(item); break;
                case "hiddenDoor": _hidden.Add(DungeonEdgeMark.Of(item.X, item.Y, item.Side!.Value)); break;
                case "warp": warps.Add((item.Cell, item.Get<DungeonPoint>("to"))); break;
                default: _kept.Add(item); break;
            }
        }

        // A link that does not run from a key to a door is dropped.
        foreach (((int X, int Y) at, CellMarks marks) in _marks.Select(entry => (entry.Key, entry.Value)).ToList())
        {
            if (marks.KeyDoor is { } door && (CellAt(at.X, at.Y) != DungeonCell.Key || !IsDoor(door.X, door.Y, door.Side)))
            {
                marks.KeyDoor = null;
                Drop(at.X, at.Y);
            }
        }

        // Each warp joins two cells, in both directions. A cell has one partner: a warp that reuses a joined cell is left out.
        foreach ((DungeonPoint from, DungeonPoint to) in warps)
        {
            if (from != to && MarksAt(from.X, from.Y)?.Partner is null && MarksAt(to.X, to.Y)?.Partner is null)
            {
                MarksFor(from.X, from.Y).Partner = to;
                MarksFor(to.X, to.Y).Partner = from;
            }
        }
    }

    /// <summary>Makes an editor for a floor file that has been checked.</summary>
    /// <param name="file">The floor.</param>
    /// <param name="registry">The registry that says what the floor's ids do; the one beside the game if none is given.</param>
    /// <returns>The editor, holding a copy; the file is not changed.</returns>
    public static FloorEditor From(FloorDocument file, FloorRegistry? registry = null) => new(file, registry ?? FloorRegistry.Default);

    /// <summary>The number of cells across.</summary>
    public int Width => _source.Width;

    /// <summary>The number of cells down.</summary>
    public int Height => _source.Height;

    /// <summary>The floor's number.</summary>
    public int Number => _source.Floor;

    /// <summary>The floor's name.</summary>
    public string Name => _source.Name;

    /// <summary>Where the party starts.</summary>
    public DungeonStart Start => _start;

    /// <summary>Says whether a setting of the entrance is on.</summary>
    /// <param name="setting">The setting.</param>
    /// <returns><see langword="true"/> if it is.</returns>
    public bool IsOn(EntranceSetting setting) => setting switch
    {
        EntranceSetting.AllowExit => _start.AllowExit,
        EntranceSetting.ExitSign => _start.ExitSign,
        EntranceSetting.ExitSignLit => _start.ExitSignLit,
        _ => _start.ExitSignSwing,
    };

    /// <summary>Turns a setting of the entrance on or off. The settings stay with the entrance when it moves.</summary>
    /// <param name="setting">The setting.</param>
    public void Toggle(EntranceSetting setting)
    {
        bool on = !IsOn(setting);
        _start = setting switch
        {
            EntranceSetting.AllowExit => _start with { AllowExit = on },
            EntranceSetting.ExitSign => _start with { ExitSign = on },
            EntranceSetting.ExitSignLit => _start with { ExitSignLit = on },
            _ => _start with { ExitSignSwing = on },
        };
    }

    /// <summary>Says whether a cell is on the floor.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns><see langword="true"/> if the cell is on the floor.</returns>
    public bool InFloor(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

    /// <summary>Tells what a cell is.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The kind of cell, or <see cref="DungeonCell.Rock"/> off the floor.</returns>
    public DungeonCell CellAt(int x, int y) => InFloor(x, y) ? TileAt(x, y).Cell : DungeonCell.Rock;

    /// <summary>Gives the tile a cell's floor is made of.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The tile of the floor layer.</returns>
    public FloorTile TileAt(int x, int y) => _registry.Tile(_legend.Floor[_floor[y][x]]);

    /// <summary>Gives the tile a cell's ceiling is made of.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The tile of the ceiling layer; the "no ceiling" tile where the floor has no ceiling grid.</returns>
    public FloorTile CeilingTileAt(int x, int y) =>
        _registry.Tile(_ceiling is null ? FloorRegistry.NoCeilingId : _legend.Ceiling[_ceiling[y][x]]);

    /// <summary>Paints a cell's floor with a tile of the floor layer, keeping what lies on the cell.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="tile">The tile; it must be of the floor layer.</param>
    /// <returns>
    /// <see langword="false"/> if it cannot go there: rock or an exit on the entrance, or a cell that is not on the floor.
    /// Nothing is changed then. Rock walls the cell in as the rock option does, and a rotator tile has a clockwise rotator.
    /// </returns>
    public bool SetFloorTile(int x, int y, FloorTile tile)
    {
        if (!InFloor(x, y) || tile.Layer != FloorLayer.Floor)
            return false;

        if (TileAt(x, y).Id == tile.Id)
            return true;

        bool entrance = (x, y) == (_start.X, _start.Y);
        if (tile.Cell is DungeonCell.Rock or DungeonCell.Exit && entrance)
            return false;

        if (tile.Cell == DungeonCell.Rock)
            SetKind(x, y, DungeonCell.Rock, false);
        else if (CellAt(x, y) == DungeonCell.Rock)
            SetKind(x, y, DungeonCell.Rock, true);

        CellMarks marks = MarksFor(x, y);
        if (tile.Cell != DungeonCell.TurnTable)
            marks.Rotator = null;
        else
            marks.Rotator ??= "CW";
        if (tile.Cell != DungeonCell.Key)
            marks.KeyDoor = null;

        _floor[y][x] = _legend.CharFor(tile);
        Drop(x, y);
        return true;
    }

    /// <summary>Puts a cell's floor back to a plain open floor, a dirt tile if the floor has dirt in it.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns><see langword="false"/> if the cell is not on the floor.</returns>
    public bool EraseFloorTile(int x, int y)
    {
        if (!InFloor(x, y))
            return false;

        IReadOnlyList<FloorTile> dirt = _registry.DirtTiles;
        bool hasDirt = _floor.Any(row => row.Any(character => dirt.Any(tile => tile.Id == _legend.Floor[character])));
        return SetFloorTile(x, y, hasDirt ? dirt[Random.Shared.Next(dirt.Count)] : _registry.Tile(FloorRegistry.PlainFloorId));
    }

    /// <summary>Paints a cell's ceiling with a tile of the ceiling layer; the floor gets a ceiling grid if it had none.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="tile">The tile; it must be of the ceiling layer.</param>
    /// <returns><see langword="false"/> if the cell is not on the floor or the tile is not a ceiling.</returns>
    public bool SetCeilingTile(int x, int y, FloorTile tile)
    {
        if (!InFloor(x, y) || tile.Layer != FloorLayer.Ceiling)
            return false;

        if (_ceiling is null)
        {
            if (tile.Id == FloorRegistry.NoCeilingId)
                return true;

            char none = _legend.CharFor(_registry.Tile(FloorRegistry.NoCeilingId));
            _ceiling = [.. Enumerable.Range(0, Height).Select(_ => Enumerable.Repeat(none, Width).ToArray())];
        }

        _ceiling[y][x] = _legend.CharFor(tile);
        return true;
    }

    /// <summary>Takes a cell's ceiling away.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns><see langword="false"/> if the cell is not on the floor.</returns>
    public bool EraseCeilingTile(int x, int y) => SetCeilingTile(x, y, _registry.Tile(FloorRegistry.NoCeilingId));

    /// <summary>Puts a wall, door or open edge on one side of a cell; the cell next to it sees the same edge.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side.</param>
    /// <param name="tile">The tile; it must be of the wall or door layer.</param>
    /// <returns>
    /// <see langword="false"/> if it cannot go there: a door beside solid rock, an open edge at the floor's rim or beside
    /// rock, or a side that is not on the floor. Nothing is changed then. A door that is replaced loses its hidden mark, its
    /// writing and the keys that opened it.
    /// </returns>
    public bool SetEdgeTile(int x, int y, Facing side, FloorTile tile)
    {
        if (!InFloor(x, y) || tile.Layer is not (FloorLayer.Wall or FloorLayer.Door))
            return false;

        FloorTile before = EdgeTileAt(x, y, side);
        if (before.Id == tile.Id)
            return true;

        (int nextX, int nextY) = new DungeonPosition(x, y, side).Relative(1, 0);
        bool rim = !InFloor(nextX, nextY);
        bool rock = CellAt(x, y) == DungeonCell.Rock || !rim && CellAt(nextX, nextY) == DungeonCell.Rock;
        if (tile.Edge is not (DungeonEdge.Wall or DungeonEdge.Open) && rock)
            return false;

        if (tile.Edge == DungeonEdge.Open && (rim || rock))
            return false;

        DungeonEdgeMark mark = DungeonEdgeMark.Of(x, y, side);
        if (before.Edge is not (DungeonEdge.Wall or DungeonEdge.Open))
        {
            _hidden.Remove(mark);
            UnlinkDoor(mark);
        }

        SetEdge(x, y, side, tile);
        return true;
    }

    /// <summary>Paints every cell joined to a cell by cells of the same floor tile with another tile.</summary>
    /// <param name="x">The column of the cell clicked.</param>
    /// <param name="y">The row of the cell clicked.</param>
    /// <param name="tile">The tile; it must be of the floor layer.</param>
    /// <returns>How many cells were painted.</returns>
    public int FillFloor(int x, int y, FloorTile tile) =>
        Fill(x, y, (cx, cy) => TileAt(cx, cy).Id, (cx, cy) => SetFloorTile(cx, cy, tile), tile.Id);

    /// <summary>Paints every cell joined to a cell by cells of the same ceiling tile with another tile.</summary>
    /// <param name="x">The column of the cell clicked.</param>
    /// <param name="y">The row of the cell clicked.</param>
    /// <param name="tile">The tile; it must be of the ceiling layer.</param>
    /// <returns>How many cells were painted.</returns>
    public int FillCeiling(int x, int y, FloorTile tile) =>
        Fill(x, y, (cx, cy) => CeilingTileAt(cx, cy).Id, (cx, cy) => SetCeilingTile(cx, cy, tile), tile.Id);

    /// <summary>
    /// Paints, breadth first, every cell joined to a cell by cells of the same tile: the flood fill behind
    /// <see cref="FillFloor"/> and <see cref="FillCeiling"/>.
    /// </summary>
    /// <param name="x">The column of the cell clicked.</param>
    /// <param name="y">The row of the cell clicked.</param>
    /// <param name="idAt">Gives the id of the tile of a cell in the layer being filled.</param>
    /// <param name="paint">Puts the new tile on a cell, and says whether it went on.</param>
    /// <param name="newId">The id of the new tile; a cell that already has it is not filled.</param>
    /// <returns>How many cells were painted.</returns>
    private int Fill(int x, int y, Func<int, int, string> idAt, Func<int, int, bool> paint, string newId)
    {
        if (!InFloor(x, y) || idAt(x, y) == newId)
            return 0;

        string old = idAt(x, y);
        var seen = new HashSet<(int, int)> { (x, y) };
        var queue = new Queue<(int X, int Y)>([(x, y)]);
        int painted = 0;
        while (queue.Count > 0)
        {
            (int cx, int cy) = queue.Dequeue();
            if (paint(cx, cy))
                painted++;
            foreach ((int dx, int dy) in NeighbourSteps)
            {
                (int nx, int ny) = (cx + dx, cy + dy);
                if (InFloor(nx, ny) && idAt(nx, ny) == old && seen.Add((nx, ny)))
                    queue.Enqueue((nx, ny));
            }
        }

        return painted;
    }

    /// <summary>Puts a tile on every edge round a rectangle of cells, such as walls round a room.</summary>
    /// <param name="left">The column of the left cells.</param>
    /// <param name="top">The row of the top cells.</param>
    /// <param name="right">The column of the right cells.</param>
    /// <param name="bottom">The row of the bottom cells.</param>
    /// <param name="tile">The tile; it must be of the wall or door layer.</param>
    /// <returns><see langword="false"/> if any edge was refused; the others are painted.</returns>
    public bool OutlineRoom(int left, int top, int right, int bottom, FloorTile tile)
    {
        bool all = true;
        for (int x = left; x <= right; x++)
        {
            all &= SetEdgeTile(x, top, Facing.North, tile);
            all &= SetEdgeTile(x, bottom, Facing.South, tile);
        }

        for (int y = top; y <= bottom; y++)
        {
            all &= SetEdgeTile(left, y, Facing.West, tile);
            all &= SetEdgeTile(right, y, Facing.East, tile);
        }

        return all;
    }

    /// <summary>Puts the plain edge back on a side: open between two open cells, a wall at the rim or beside rock.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side.</param>
    /// <returns><see langword="false"/> if the cell is not on the floor.</returns>
    public bool EraseEdgeTile(int x, int y, Facing side)
    {
        if (!InFloor(x, y))
            return false;

        DungeonEdge blank = CellAt(x, y) == DungeonCell.Rock ? DungeonEdge.Wall : BlankEdge(x, y, side);
        return SetEdgeTile(x, y, side, _registry.EdgeTile(blank)) || EdgeAt(x, y, side) == blank;
    }

    /// <summary>Tells what lies on one side of a cell.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side.</param>
    /// <returns>The kind of edge, ignoring whether it is hidden.</returns>
    public DungeonEdge EdgeAt(int x, int y, Facing side) => EdgeTileAt(x, y, side).Edge;

    /// <summary>Gives the tile on one side of a cell.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side.</param>
    /// <returns>The tile of the edges grid, an open edge, a wall or a door.</returns>
    public FloorTile EdgeTileAt(int x, int y, Facing side) => _registry.Tile(_legend.Edges[_edges[EdgeRow(y, side)][EdgeColumn(x, side)]]);

    /// <summary>Puts a tile on one side of a cell, giving the legend a character for the tile if it has none yet.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side.</param>
    /// <param name="tile">The tile, of the wall or door layer.</param>
    private void SetEdge(int x, int y, Facing side, FloorTile tile) => _edges[EdgeRow(y, side)][EdgeColumn(x, side)] = _legend.CharFor(tile);

    /// <summary>Says whether the door on one side of a cell is hidden.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side.</param>
    /// <returns><see langword="true"/> if the edge is marked hidden.</returns>
    public bool IsHidden(int x, int y, Facing side) => _hidden.Contains(DungeonEdgeMark.Of(x, y, side));

    /// <summary>Finds the cell at the other end of a teleporter.</summary>
    /// <param name="x">The column of one end of a teleporter.</param>
    /// <param name="y">The row of one end of a teleporter.</param>
    /// <returns>The other end, or <see langword="null"/> if the cell is not a teleporter.</returns>
    public (int X, int Y)? TeleporterPartner(int x, int y) =>
        MarksAt(x, y)?.Partner is { } partner ? (partner.X, partner.Y) : null;

    /// <summary>Joins two cells as the two ends of a teleporter, so the party entering either is sent to the other.</summary>
    /// <param name="ax">The column of the first cell.</param>
    /// <param name="ay">The row of the first cell.</param>
    /// <param name="bx">The column of the second cell.</param>
    /// <param name="by">The row of the second cell.</param>
    /// <returns>
    /// <see langword="false"/> if the cells are the same cell, either is off the floor, or either is solid rock; nothing is
    /// changed then. A cell that was already an end of another teleporter leaves it, and that teleporter is cut.
    /// </returns>
    public bool Pair(int ax, int ay, int bx, int by)
    {
        if ((ax, ay) == (bx, by) || !InFloor(ax, ay) || !InFloor(bx, by) || CellAt(ax, ay) == DungeonCell.Rock || CellAt(bx, by) == DungeonCell.Rock)
            return false;

        Unpair(ax, ay);
        Unpair(bx, by);
        MarksFor(ax, ay).Partner = new DungeonPoint(bx, by);
        MarksFor(bx, by).Partner = new DungeonPoint(ax, ay);
        return true;
    }

    /// <summary>Finds the door a key opens.</summary>
    /// <param name="x">The column of a key cell.</param>
    /// <param name="y">The row of a key cell.</param>
    /// <returns>The door's edge, or <see langword="null"/> if the cell is not a key or its key is not linked.</returns>
    public DungeonEdgeMark? KeyDoorOf(int x, int y) => CellAt(x, y) == DungeonCell.Key ? MarksAt(x, y)?.KeyDoor : null;

    /// <summary>Finds the door on a side of a cell, for picking a door to link a key to.</summary>
    /// <param name="x">The cell's column.</param>
    /// <param name="y">The cell's row.</param>
    /// <param name="side">The side.</param>
    /// <returns><see langword="true"/> if that edge is a door of any kind, one-way or not, hidden or not.</returns>
    public bool IsDoor(int x, int y, Facing side) => InFloor(x, y) && EdgeAt(x, y, side) is not (DungeonEdge.Open or DungeonEdge.Wall);

    /// <summary>Links a key to the door it opens, replacing the door it opened before. A door may have several keys; a key opens one door.</summary>
    /// <param name="x">The column of the key's cell.</param>
    /// <param name="y">The row of the key's cell.</param>
    /// <param name="doorX">The column of a cell the door is on a side of.</param>
    /// <param name="doorY">The row of that cell.</param>
    /// <param name="side">The side of that cell the door is on.</param>
    /// <returns><see langword="false"/> if the cell is not a key or the edge is not a door; nothing is changed then.</returns>
    public bool LinkKey(int x, int y, int doorX, int doorY, Facing side)
    {
        if (CellAt(x, y) != DungeonCell.Key || !IsDoor(doorX, doorY, side))
            return false;

        MarksFor(x, y).KeyDoor = DungeonEdgeMark.Of(doorX, doorY, side);
        return true;
    }

    /// <summary>What has been set on a cell besides its kind.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The marks, or <see langword="null"/> if none are set.</returns>
    public CellMarks? MarksAt(int x, int y) => _marks.GetValueOrDefault((x, y));

    /// <summary>Says whether an option is on for a cell.</summary>
    /// <param name="option">The option's name; see <see cref="FloorOptions"/>.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns><see langword="true"/> if the option is on.</returns>
    public bool IsOn(string option, int x, int y)
    {
        CellMarks? marks = MarksAt(x, y);
        DungeonCell cell = CellAt(x, y);
        return option switch
        {
            FloorOptions.StairsUp => cell == DungeonCell.UpStairs,
            FloorOptions.StairsDown => cell == DungeonCell.DownStairs,
            FloorOptions.Darkness => cell == DungeonCell.DarkFloor,
            FloorOptions.Inaccessible => cell == DungeonCell.Rock,
            FloorOptions.Pit => cell == DungeonCell.Pit,
            FloorOptions.Chute => cell == DungeonCell.Shoot,
            FloorOptions.Key => cell == DungeonCell.Key,
            FloorOptions.Chest => cell == DungeonCell.Chest,
            FloorOptions.Exit => cell == DungeonCell.Exit,
            FloorOptions.Entrance => (x, y) == (Start.X, Start.Y),
            FloorOptions.RotatorClockwise => cell == DungeonCell.TurnTable && marks?.Rotator == "CW",
            FloorOptions.RotatorCounterClockwise => cell == DungeonCell.TurnTable && marks?.Rotator == "CCW",
            FloorOptions.MagicSeal => marks?.MagicSeal == true,
            FloorOptions.SpecialEvent => marks?.SpecialEvent == true,
            FloorOptions.Message => marks?.Message is not null,
            FloorOptions.Comment => marks?.Comment is not null,
            FloorOptions.Combat => marks?.Combat is not null,
            FloorOptions.Teleporter => marks?.Partner is not null,
            _ when FloorOptions.TorchSide(option) is { } side => marks?.Torches.Contains(FloorOptions.Letter(side)) == true,
            _ => IsDoorOn(option, x, y),
        };
    }

    /// <summary>The text beside an option that has one.</summary>
    /// <param name="option">The option's name; one of <see cref="FloorOptions.WithText"/>, or <see cref="FloorOptions.Combat"/> for the mob picked.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The text, empty if none is set.</returns>
    public string TextOf(string option, int x, int y)
    {
        CellMarks? marks = MarksAt(x, y);
        return option switch
        {
            FloorOptions.Message => marks?.Message ?? "",
            FloorOptions.Comment => marks?.Comment ?? "",
            FloorOptions.Combat => marks?.Combat ?? "",
            _ => "",
        };
    }

    /// <summary>Sets the text beside an option, or the mob picked for a combat, if the option is on.</summary>
    /// <param name="option">The option's name; one of <see cref="FloorOptions.WithText"/>, or <see cref="FloorOptions.Combat"/>.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="text">The new text.</param>
    public void SetText(string option, int x, int y, string text)
    {
        if (!IsOn(option, x, y))
            return;

        CellMarks marks = MarksFor(x, y);
        switch (option)
        {
            case FloorOptions.Message: marks.Message = text; break;
            case FloorOptions.Comment: marks.Comment = text; break;
            case FloorOptions.Combat: marks.Combat = text; break;
        }
    }

    /// <summary>Finds the decorations on the door face viewed from the given square.</summary>
    internal DoorDetails DetailsAt(DungeonEdgeMark face) => _doorDetails.GetValueOrDefault(face) ?? new DoorDetails();

    /// <summary>Changes the decorations on an existing door face.</summary>
    internal void SetDoorDetails(DungeonEdgeMark face, DoorDetails details)
    {
        if (!IsDoor(face.X, face.Y, face.Side) || !DoorDetails.TryInk(details.Ink, out uint rgb) || !DoorDetails.IsOpens(details.Opens))
            return;

        details = details with { Ink = $"#{rgb:X6}" };
        if (details == new DoorDetails())
            _doorDetails.Remove(face);
        else
            _doorDetails[face] = details;
    }

    /// <summary>Gets the tile style of a door in the editor.</summary>
    internal DungeonDoorStyle DoorStyleAt(int x, int y, Facing side) =>
        _registry.Tile(_legend.Edges[_edges[EdgeRow(y, side)][EdgeColumn(x, side)]]).Door;

    /// <summary>Changes the appearance of a visible two-way door on an edge.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side of the cell.</param>
    /// <param name="style">The style to apply.</param>
    public void SetDoorStyle(int x, int y, Facing side, DungeonDoorStyle style)
    {
        if (InFloor(x, y) && EdgeAt(x, y, side) == DungeonEdge.Door && !IsHidden(x, y, side))
            SetEdge(x, y, side, _registry.DoorTile(style));
    }

    /// <summary>Turns an option on or off for a cell. Turning on a kind of cell replaces the kind it had.</summary>
    /// <param name="option">The option's name; see <see cref="FloorOptions"/>.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="doorStyle">The style of a visible two-way door being placed.</param>
    /// <returns>
    /// <see langword="false"/> if the option cannot be set there: a door beside solid rock, anything on rock, rock on the
    /// entrance, the entrance on an exit, an exit on the entrance, or a cell that is not on the floor. Nothing is changed then.
    /// </returns>
    public bool Toggle(string option, int x, int y, DungeonDoorStyle doorStyle = DungeonDoorStyle.Oak)
    {
        if (!InFloor(x, y))
            return false;

        bool on = IsOn(option, x, y);
        switch (option)
        {
            case FloorOptions.StairsUp: return SetKind(x, y, DungeonCell.UpStairs, on);
            case FloorOptions.StairsDown: return SetKind(x, y, DungeonCell.DownStairs, on);
            case FloorOptions.Darkness: return SetKind(x, y, DungeonCell.DarkFloor, on);
            case FloorOptions.Inaccessible: return SetKind(x, y, DungeonCell.Rock, on);
            case FloorOptions.Pit: return SetKind(x, y, DungeonCell.Pit, on);
            case FloorOptions.Chute: return SetKind(x, y, DungeonCell.Shoot, on);
            case FloorOptions.Key: return SetKind(x, y, DungeonCell.Key, on);
            case FloorOptions.Chest: return SetKind(x, y, DungeonCell.Chest, on);
            case FloorOptions.Exit:
                return (x, y) != (Start.X, Start.Y) && SetKind(x, y, DungeonCell.Exit, on);
            case FloorOptions.Entrance:
                // The entrance only moves: a floor always has one.
                if (CellAt(x, y) is DungeonCell.Rock or DungeonCell.Exit)
                    return false;

                _start = _start with { X = x, Y = y };
                return true;
            case FloorOptions.RotatorClockwise: return SetKind(x, y, DungeonCell.TurnTable, on, "CW");
            case FloorOptions.RotatorCounterClockwise: return SetKind(x, y, DungeonCell.TurnTable, on, "CCW");
        }

        if (CellAt(x, y) == DungeonCell.Rock)
            return false;

        CellMarks marks = MarksFor(x, y);
        switch (option)
        {
            case FloorOptions.MagicSeal: marks.MagicSeal = !on; break;
            case FloorOptions.SpecialEvent: marks.SpecialEvent = !on; break;
            case FloorOptions.Message: marks.Message = on ? null : ""; break;
            case FloorOptions.Comment: marks.Comment = on ? null : ""; break;
            case FloorOptions.Combat: marks.Combat = on ? null : FloorOptions.RandomMob; break;
            case FloorOptions.Teleporter:
                // A teleporter is begun with Pair; turning it off cuts both ends.
                if (!on)
                    return false;

                Unpair(x, y);
                break;
            case var _ when FloorOptions.TorchSide(option) is { } side: marks.Torches = FloorOptions.FlipTorch(marks.Torches, side); break;
            default:
                Drop(x, y);
                return ToggleDoor(option, x, y, on, doorStyle);
        }

        Drop(x, y);
        return true;
    }

    /// <summary>Says whether a square holds nothing: open floor with no marks, open to its neighbours and walled only at the floor's edge or beside rock.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns><see langword="true"/> if <see cref="Clear"/> would change nothing.</returns>
    public bool IsBlank(int x, int y) => !InFloor(x, y)
        || CellAt(x, y) == DungeonCell.Floor && (MarksAt(x, y)?.IsEmpty ?? true) && !_kept.Any(item => item.X == x && item.Y == y)
        && Enum.GetValues<Facing>().All(side => EdgeAt(x, y, side) == BlankEdge(x, y, side) && !IsHidden(x, y, side));

    /// <summary>
    /// Removes everything from a square: what it is, its marks and teleporter, and the doors and walls on its sides, which
    /// are left open except at the floor's edge and beside rock. The entrance stays, as a floor always has one.
    /// </summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    public void Clear(int x, int y)
    {
        if (!InFloor(x, y))
            return;

        Unpair(x, y);
        _marks.Remove((x, y));
        _kept.RemoveAll(item => item.X == x && item.Y == y);
        SetCell(x, y, DungeonCell.Floor);
        foreach (Facing side in Enum.GetValues<Facing>())
        {
            DungeonEdge blank = BlankEdge(x, y, side);
            if (EdgeAt(x, y, side) == blank && !IsHidden(x, y, side))
                continue;

            SetEdge(x, y, side, _registry.EdgeTile(blank));
            _hidden.Remove(DungeonEdgeMark.Of(x, y, side));
            UnlinkDoor(DungeonEdgeMark.Of(x, y, side));
        }
    }

    /// <summary>Tells what a side of a square is on a blank floor, once the square itself is open.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side.</param>
    /// <returns>A wall at the rim or beside rock; otherwise open.</returns>
    private DungeonEdge BlankEdge(int x, int y, Facing side)
    {
        (int nextX, int nextY) = new DungeonPosition(x, y, side).Relative(1, 0);
        return !InFloor(nextX, nextY) || CellAt(nextX, nextY) == DungeonCell.Rock ? DungeonEdge.Wall : DungeonEdge.Open;
    }

    /// <summary>Keeps the wall styles assigned when the floor was written successfully.</summary>
    /// <param name="saved">The saved floor, whose edges now include wall style characters.</param>
    internal void AcceptSavedMap(FloorDocument saved)
    {
        _legend = saved.Legend.Copy();
        for (int row = 0; row < _edges.Length; row++)
            saved.Layers.Edges[row].CopyTo(0, _edges[row], 0, _edges[row].Length);
    }

    /// <summary>Writes the floor, with its edits, as a floor file.</summary>
    /// <returns>
    /// The file. Its objects are those the cells' options make, plus those the editor keeps as they were; each teleporter
    /// is one <c>warp</c>, on the cell that comes first (row, then column).
    /// </returns>
    public FloorDocument ToFile()
    {
        var objects = new List<FloorObject>(_kept);
        foreach (((int x, int y), CellMarks marks) in _marks)
        {
            if (marks.MagicSeal)
                objects.Add(FloorObject.Of("magicSeal", x, y));
            if (marks.Message is not null)
                objects.Add(FloorObject.Of("message", x, y, null, ("text", marks.Message)));
            if (marks.Comment is not null)
                objects.Add(FloorObject.Of("comment", x, y, null, ("text", marks.Comment)));
            if (marks.KeyDoor is { } door)
                objects.Add(FloorObject.Of("key", x, y, null, ("opens", door)));
            if (marks.Rotator is not null)
                objects.Add(FloorObject.Of("rotator", x, y, null, ("direction", marks.Rotator)));
            if (marks.Combat is not null)
                objects.Add(FloorObject.Of("combat", x, y, null, ("mob", marks.Combat)));
            if (marks.SpecialEvent)
                objects.Add(FloorObject.Of("specialEvent", x, y));
            objects.AddRange(marks.Torches.Select(letter => FloorObject.Of("torch", x, y, FloorOptions.SideOf(letter)!.Value)));
            if (marks.Partner is { } partner && (y, x).CompareTo((partner.Y, partner.X)) < 0)
                objects.Add(FloorObject.Of("warp", x, y, null, ("to", partner)));
        }

        objects.AddRange(_doorDetails.Select(pair => FloorObject.Of("doorDetails", pair.Key.X, pair.Key.Y, pair.Key.Side,
            [("leftTorch", pair.Value.LeftTorch), ("rightTorch", pair.Value.RightTorch), ("text", pair.Value.Text), ("ink", pair.Value.Ink),
                .. pair.Value.Opens.Length == 0 ? [] : (ReadOnlySpan<(string, object)>)[("opens", pair.Value.Opens)]])));
        objects.AddRange(_hidden.Select(mark => FloorObject.Of("hiddenDoor", mark.X, mark.Y, mark.Side)));
        FloorLegend legend = _legend.Copy();
        return _source with
        {
            Start = _start,
            Legend = legend,
            Layers = new FloorLayers([.. _floor.Select(row => new string(row))], _ceiling?.Select(row => new string(row)).ToArray(), [.. _edges.Select(row => new string(row))]),
            Objects = FloorDocument.Sorted(objects, _registry),
        };
    }

    /// <summary>Adds a torch on a side to a set of torches.</summary>
    /// <param name="torches">The sides that have one now, as letters.</param>
    /// <param name="side">The side to add.</param>
    /// <returns>The new set, in the order <c>NESW</c>.</returns>
    private static string AddTorch(string torches, Facing side) =>
        new([.. FloorOptions.SideLetters.Where(letter => torches.Contains(letter) || letter == FloorOptions.Letter(side))]);

    /// <summary>Finds the row of the edges grid that holds one side of a cell.</summary>
    /// <param name="y">The cell's row.</param>
    /// <param name="side">The side.</param>
    /// <returns>The row of the edges grid.</returns>
    private static int EdgeRow(int y, Facing side) => side switch
    {
        Facing.North => 2 * y,
        Facing.South => 2 * y + 2,
        _ => 2 * y + 1,
    };

    /// <summary>Finds the column of the edges grid that holds one side of a cell.</summary>
    /// <param name="x">The cell's column.</param>
    /// <param name="side">The side.</param>
    /// <returns>The column of the edges grid.</returns>
    private static int EdgeColumn(int x, Facing side) => side switch
    {
        Facing.West => 2 * x,
        Facing.East => 2 * x + 2,
        _ => 2 * x + 1,
    };

    /// <summary>Gives a cell's marks, making them if the cell has none yet.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The marks, which the editor keeps.</returns>
    private CellMarks MarksFor(int x, int y)
    {
        if (!_marks.TryGetValue((x, y), out CellMarks? marks))
            _marks[(x, y)] = marks = new CellMarks();

        return marks;
    }

    /// <summary>Forgets a cell's marks once none is left, so a cell that was only looked at is not written.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    private void Drop(int x, int y)
    {
        if (_marks.TryGetValue((x, y), out CellMarks? marks) && marks.IsEmpty)
            _marks.Remove((x, y));
    }

    /// <summary>Says whether a door option is on for a cell: the side has that kind of door, hidden or not as the option says.</summary>
    /// <param name="option">The option, such as <c>door:N</c>.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns><see langword="true"/> if it is on; <see langword="false"/> also for an option that is not a door.</returns>
    private bool IsDoorOn(string option, int x, int y)
    {
        if (!TryParseDoor(option, out string kind, out Facing side))
            return false;

        DungeonEdge edge = EdgeAt(x, y, side);
        bool hidden = IsHidden(x, y, side);
        return kind switch
        {
            FloorOptions.VisibleDoor => edge == DungeonEdge.Door && !hidden,
            FloorOptions.HiddenDoor => edge == DungeonEdge.Door && hidden,
            FloorOptions.VisibleOneWay => edge == DungeonEdges.OneWayToward(side) && !hidden,
            _ => edge == DungeonEdges.OneWayToward(side) && hidden,
        };
    }

    /// <summary>Reads a door option: its kind and the side it is on.</summary>
    /// <param name="option">The option, such as <c>door:N</c>.</param>
    /// <param name="kind">The kind, one of the door option names, or empty if the option is not a door.</param>
    /// <param name="side">The side, or north if the option is not a door.</param>
    /// <returns><see langword="true"/> if the option is a door on a side.</returns>
    private static bool TryParseDoor(string option, out string kind, out Facing side)
    {
        kind = "";
        side = Facing.North;
        string[] parts = option.Split(':');
        if (parts.Length != 2 || parts[1].Length != 1
            || parts[0] is not (FloorOptions.VisibleDoor or FloorOptions.HiddenDoor or FloorOptions.VisibleOneWay or FloorOptions.HiddenOneWay))
            return false;

        if (FloorOptions.SideOf(parts[1][0]) is not { } parsed)
            return false;

        kind = parts[0];
        side = parsed;
        return true;
    }

    /// <summary>
    /// Turns a door option on or off: a door that is on is taken away and leaves a wall; otherwise the edge becomes the door,
    /// unless solid rock is beside it.
    /// </summary>
    /// <param name="option">The door option, such as <c>door:N</c>.</param>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="on">Whether the option is on now.</param>
    /// <param name="style">The style of a visible two-way door.</param>
    /// <returns><see langword="false"/> if the option is not a door or rock is in the way.</returns>
    private bool ToggleDoor(string option, int x, int y, bool on, DungeonDoorStyle style)
    {
        if (!TryParseDoor(option, out string kind, out Facing side))
            return false;

        DungeonEdgeMark mark = DungeonEdgeMark.Of(x, y, side);
        if (on)
        {
            SetEdge(x, y, side, _registry.EdgeTile(DungeonEdge.Wall));
            _hidden.Remove(mark);
            UnlinkDoor(mark);
            return true;
        }

        (int nextX, int nextY) = new DungeonPosition(x, y, side).Relative(1, 0);
        if (CellAt(x, y) == DungeonCell.Rock || InFloor(nextX, nextY) && CellAt(nextX, nextY) == DungeonCell.Rock)
            return false;

        bool oneWay = kind is FloorOptions.VisibleOneWay or FloorOptions.HiddenOneWay;
        SetEdge(x, y, side, oneWay ? _registry.EdgeTile(DungeonEdges.OneWayToward(side)) : _registry.DoorTile(kind == FloorOptions.VisibleDoor ? style : DungeonDoorStyle.Arched));
        if (kind is FloorOptions.HiddenDoor or FloorOptions.HiddenOneWay)
            _hidden.Add(mark);
        else
            _hidden.Remove(mark);

        return true;
    }

    /// <summary>
    /// Sets the kind of a cell, or clears it to an open floor if it already is that kind (and turn direction). Rock walls the
    /// cell in and takes everything off it.
    /// </summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="kind">The kind.</param>
    /// <param name="on">Whether the cell is that kind now.</param>
    /// <param name="rotator">The turn direction of a rotator; otherwise <see langword="null"/>.</param>
    /// <returns><see langword="false"/> if rock would cover the entrance.</returns>
    private bool SetKind(int x, int y, DungeonCell kind, bool on, string? rotator = null)
    {
        if (kind == DungeonCell.Rock && !on)
        {
            if (Start.X == x && Start.Y == y)
                return false;

            SetCell(x, y, DungeonCell.Rock);
            foreach (Facing side in Enum.GetValues<Facing>())
            {
                if (EdgeAt(x, y, side) != DungeonEdge.Wall)
                    SetEdge(x, y, side, _registry.EdgeTile(DungeonEdge.Wall));
                _hidden.Remove(DungeonEdgeMark.Of(x, y, side));
                UnlinkDoor(DungeonEdgeMark.Of(x, y, side));
            }

            Unpair(x, y);
            _marks.Remove((x, y));
            _kept.RemoveAll(item => item.X == x && item.Y == y);
            return true;
        }

        CellMarks marks = MarksFor(x, y);
        marks.Rotator = null;
        marks.KeyDoor = null;
        if (on)
            SetCell(x, y, DungeonCell.Floor);
        else
        {
            SetCell(x, y, kind);
            marks.Rotator = rotator;
        }

        Drop(x, y);
        return true;
    }

    /// <summary>
    /// Gives a cell the tile of a kind. A floor that has dirt in it gets dirt in the cells that become open floor, so it
    /// stays of a piece.
    /// </summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="kind">The kind.</param>
    private void SetCell(int x, int y, DungeonCell kind)
    {
        IReadOnlyList<FloorTile> dirt = _registry.DirtTiles;
        bool hasDirt = kind == DungeonCell.Floor && _floor.Any(row => row.Any(character => dirt.Any(tile => tile.Id == _legend.Floor[character])));
        _floor[y][x] = _legend.CharFor(hasDirt ? dirt[Random.Shared.Next(dirt.Count)] : _registry.CellTile(kind));
    }

    /// <summary>Forgets what was set on a door that goes away: its details, and the links of the keys that opened it.</summary>
    /// <param name="door">The door.</param>
    private void UnlinkDoor(DungeonEdgeMark door)
    {
        foreach (DungeonEdgeMark face in _doorDetails.Keys.Where(face => DungeonEdgeMark.Of(face.X, face.Y, face.Side) == door).ToArray())
            _doorDetails.Remove(face);

        foreach (((int X, int Y) at, CellMarks marks) in _marks.Select(entry => (entry.Key, entry.Value)).ToList())
        {
            if (marks.KeyDoor == door)
            {
                marks.KeyDoor = null;
                Drop(at.X, at.Y);
            }
        }
    }

    /// <summary>Cuts a cell's teleporter, so neither end has one any more.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    private void Unpair(int x, int y)
    {
        if (MarksAt(x, y)?.Partner is not { } partner)
            return;

        _marks[(x, y)].Partner = null;
        Drop(x, y);
        if (_marks.TryGetValue((partner.X, partner.Y), out CellMarks? other))
        {
            other.Partner = null;
            Drop(partner.X, partner.Y);
        }
    }
}
