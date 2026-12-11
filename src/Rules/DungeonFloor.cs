// 261211_code
// 261211_documentation

namespace Dungine.Rules;

/// <summary>The appearance of a dungeon door.</summary>
internal enum DungeonDoorStyle
{
    /// <summary>The original wooden door in a stone arch.</summary>
    Arched = 'd',
    /// <summary>A rectangular oak door.</summary>
    Oak = 'o',
    /// <summary>A rectangular steel plate door.</summary>
    Steel = 's',
}

/// <summary>What a cell of a dungeon floor is.</summary>
internal enum DungeonCell
{
    /// <summary>An open floor, lit.</summary>
    Floor,
    /// <summary>Solid rock; no one can enter it.</summary>
    Rock,
    /// <summary>A dark floor, where the party cannot see.</summary>
    DarkFloor,
    /// <summary>A stair down to the next floor.</summary>
    DownStairs,
    /// <summary>A stair up to the floor above.</summary>
    UpStairs,
    /// <summary>A key item.</summary>
    Key,
    /// <summary>A pit.</summary>
    Pit,
    /// <summary>A turn table, which spins the party.</summary>
    TurnTable,
    /// <summary>A shoot, a chute down to a lower floor.</summary>
    Shoot,
    /// <summary>A chest on the floor. It holds nothing and does nothing yet.</summary>
    Chest,
    /// <summary>The way out: the party stepping onto it goes back to the town.</summary>
    Exit,
}

/// <summary>What stands between two neighbouring cells of a dungeon floor, or at the floor's edge.</summary>
internal enum DungeonEdge
{
    /// <summary>Nothing: the party walks through.</summary>
    Open,
    /// <summary>A wall.</summary>
    Wall,
    /// <summary>A door that opens both ways.</summary>
    Door,
    /// <summary>A door that opens only for the party walking north (up the map).</summary>
    OneWayNorth,
    /// <summary>A door that opens only for the party walking east (to the right).</summary>
    OneWayEast,
    /// <summary>A door that opens only for the party walking south (down the map).</summary>
    OneWaySouth,
    /// <summary>A door that opens only for the party walking west (to the left).</summary>
    OneWayWest,
}

/// <summary>Helps with the kinds of <see cref="DungeonEdge"/>.</summary>
internal static class DungeonEdges
{
    /// <summary>Gives the one-way door that opens for the party walking a way.</summary>
    /// <param name="direction">The way the party walks.</param>
    /// <returns>The one-way door.</returns>
    public static DungeonEdge OneWayToward(Facing direction) => direction switch
    {
        Facing.North => DungeonEdge.OneWayNorth,
        Facing.East => DungeonEdge.OneWayEast,
        Facing.South => DungeonEdge.OneWaySouth,
        _ => DungeonEdge.OneWayWest,
    };
}

/// <summary>A cell of a dungeon floor.</summary>
/// <param name="X">The column, counted from 0 at the left.</param>
/// <param name="Y">The row, counted from 0 at the top.</param>
internal readonly record struct DungeonPoint(int X, int Y);

/// <summary>The cells and edges of a dungeon floor.</summary>
internal sealed class DungeonFloor
{
    private readonly FloorTile[] _cells;
    private readonly FloorTile[]? _ceilings;
    private readonly FloorTile[] _edges;
    private readonly int _edgeWidth;
    private readonly DungeonWarp[] _warps;
    private readonly FloorObject[] _objects;
    private readonly Dictionary<(int X, int Y), List<FloorObject>> _objectsByCell = [];
    private readonly Dictionary<DungeonPoint, HangingExitSign> _exitSigns = [];
    private readonly Dictionary<(int X, int Y), string> _messages = [];
    private readonly Dictionary<(int X, int Y), string> _torches = [];
    private readonly Dictionary<(int X, int Y), string> _combats = [];
    private readonly Dictionary<DungeonEdgeMark, List<DungeonPoint>> _locks = [];
    private readonly List<(float X, float Y, int Seed)> _doorLights = [];

    /// <summary>Reads a floor whose file has been checked: every id in it names a tile of the registry.</summary>
    /// <param name="file">The checked file.</param>
    /// <param name="registry">The registry that says what the file's ids do.</param>
    internal DungeonFloor(FloorDocument file, FloorRegistry registry)
    {
        Number = file.Floor;
        Name = file.Name;
        EntryMessage = file.EntryMessage;
        Start = file.Start;
        Width = file.Width;
        Height = file.Height;
        _edgeWidth = 2 * Width + 1;
        _cells = [.. file.Layers.Floor.SelectMany(row => row.Select(character => registry.Tile(file.Legend.Floor[character])))];
        _ceilings = file.Layers.Ceiling?.SelectMany(row => row.Select(character => registry.Tile(file.Legend.Ceiling[character]))).ToArray();
        _edges = [.. file.Layers.Edges.SelectMany((row, y) => row.Select((character, x) =>
            (x + y) % 2 == 1 ? registry.Tile(file.Legend.Edges[character]) : registry.Tile(FloorRegistry.OpenEdgeId)))];
        _objects = file.Objects;
        var warps = new List<DungeonWarp>();
        var torches = new Dictionary<(int X, int Y), List<char>>();
        foreach (FloorObject item in _objects)
        {
            (int X, int Y) cell = (item.X, item.Y);
            if (!_objectsByCell.TryGetValue(cell, out List<FloorObject>? here))
                _objectsByCell[cell] = here = [];
            here.Add(item);
            switch (item.Id)
            {
                case "message": _messages[cell] = item.Get<string>("text") ?? ""; break;
                case "combat" when !string.IsNullOrWhiteSpace(item.Get<string>("mob")): _combats[cell] = item.Get<string>("mob")!; break;
                case "torch" when item.Side is { } side:
                    if (!torches.TryGetValue(cell, out List<char>? sides))
                        torches[cell] = sides = [];
                    sides.Add(FloorOptions.Letter(side));
                    break;
                case "doorDetails" when item.Side is { } doorSide:
                    DoorDetails details = DoorDetails.From(item);
                    int offsetX = doorSide == Facing.East ? 1 : doorSide == Facing.West ? -1 : 0;
                    int offsetY = doorSide == Facing.South ? 1 : doorSide == Facing.North ? -1 : 0;
                    float lightX = item.X + 0.5f + offsetX * TorchOffset;
                    float lightY = item.Y + 0.5f + offsetY * TorchOffset;
                    if (details.LeftTorch)
                        _doorLights.Add((lightX + offsetY * DoorTorchSpread, lightY - offsetX * DoorTorchSpread, TorchSeed(item.X, item.Y, doorSide, 1)));
                    if (details.RightTorch)
                        _doorLights.Add((lightX - offsetY * DoorTorchSpread, lightY + offsetX * DoorTorchSpread, TorchSeed(item.X, item.Y, doorSide, 2)));
                    break;
                case "warp" when item.Get<DungeonPoint?>("to") is { } to: warps.Add(new DungeonWarp(item.Cell, to)); break;
                case "key" when item.Get<DungeonEdgeMark?>("opens") is { } door:
                    if (!_locks.TryGetValue(door, out List<DungeonPoint>? keys))
                        _locks[door] = keys = [];
                    keys.Add(item.Cell);
                    break;
            }
        }

        _warps = [.. warps];
        foreach (((int X, int Y) cell, List<char> sides) in torches)
            _torches[cell] = new string([.. FloorOptions.SideLetters.Where(sides.Contains)]);

        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (CellAt(x, y) == DungeonCell.Exit)
                    _exitSigns[new DungeonPoint(x, y)] = new HangingExitSign(Lit: true, Swings: true);
        if (Start.ExitSign)
            _exitSigns.TryAdd(new DungeonPoint(Start.X, Start.Y), new HangingExitSign(Start.ExitSignLit, Start.ExitSignSwing));
    }

    /// <summary>Finds the details on the door face that looks into a square.</summary>
    internal DoorDetails? DetailsAt(DungeonEdgeMark face) =>
        ObjectsAt(face.X, face.Y).FirstOrDefault(item => item.Id == "doorDetails" && item.Side == face.Side) is { } item
            ? DoorDetails.From(item) : null;

    /// <summary>Finds which way a door swings when the party walks through it.</summary>
    /// <param name="face">The door as seen from the square the party leaves: that square and the side of it the door is on.</param>
    /// <returns>
    /// The swing the door face of the square the party leaves asks for; failing that, the one the door face on the far side
    /// asks for; failing that, away from the party.
    /// </returns>
    internal DoorSwing SwingOf(DungeonEdgeMark face)
    {
        if (DetailsAt(face)?.Opens is { Length: > 0 } own)
            return own == DoorDetails.Inward ? DoorSwing.Toward : DoorSwing.Away;

        (int x, int y) = new DungeonPosition(face.X, face.Y, face.Side).Relative(1, 0);
        var far = new DungeonEdgeMark(x, y, (Facing)(((int)face.Side + 2) % 4));
        return DetailsAt(far)?.Opens is { Length: > 0 } other && other == DoorDetails.Outward ? DoorSwing.Toward : DoorSwing.Away;
    }

    /// <summary>The floor's number, from 1.</summary>
    public int Number { get; }

    /// <summary>The floor's name.</summary>
    public string Name { get; }

    /// <summary>The first line of the message log when the party arrives.</summary>
    public string EntryMessage { get; }

    /// <summary>Where the party starts.</summary>
    public DungeonStart Start { get; }

    /// <summary>The number of cells across.</summary>
    public int Width { get; }

    /// <summary>The number of cells down.</summary>
    public int Height { get; }

    /// <summary>The combat set on a cell.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>A mob's folder name or <c>Random</c>, or <see langword="null"/> if the cell has no combat.</returns>
    public string? CombatAt(int x, int y) => _combats.GetValueOrDefault((x, y));

    /// <summary>Tells what a cell is.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The cell, or <see cref="DungeonCell.Rock"/> outside the floor.</returns>
    public DungeonCell CellAt(int x, int y) => InFloor(x, y) ? _cells[y * Width + x].Cell : DungeonCell.Rock;

    /// <summary>Gives the id of the registry tile a cell's floor is made of.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The id, such as <c>floor.dirt.a</c>, or <see langword="null"/> outside the floor.</returns>
    public string? FloorIdAt(int x, int y) => InFloor(x, y) ? _cells[y * Width + x].Id : null;

    /// <summary>Gives the id of the registry tile a cell's ceiling is made of.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The id, such as <c>ceiling.stone</c>, or <see langword="null"/> outside the floor or on a floor with no ceiling layer.</returns>
    public string? CeilingIdAt(int x, int y) => CeilingAt(x, y)?.Id;

    /// <summary>Gets the ceiling tile at a cell, if the floor has a ceiling layer.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The registry tile, or <see langword="null"/> outside the floor or when the layer is absent.</returns>
    internal FloorTile? CeilingAt(int x, int y) => InFloor(x, y) ? _ceilings?[y * Width + x] : null;

    /// <summary>Lists the objects on a cell and on its sides, in the order the file keeps them.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The objects; none if the cell has none or is outside the floor.</returns>
    public IReadOnlyList<FloorObject> ObjectsAt(int x, int y) => _objectsByCell.TryGetValue((x, y), out List<FloorObject>? here) ? here : [];

    /// <summary>Every object on the floor, in the order the file keeps them.</summary>
    public IReadOnlyList<FloorObject> Objects => _objects;

    /// <summary>Tells what lies between a cell and its neighbour on one side.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side of the cell.</param>
    /// <returns>The edge, or <see cref="DungeonEdge.Wall"/> if the cell is outside the floor.</returns>
    public DungeonEdge EdgeToward(int x, int y, Facing side) => InFloor(x, y) ? EdgeTile(x, y, side).Edge : DungeonEdge.Wall;

    /// <summary>Gets the texture index of a cell's dirt floor.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The zero-based index in the dirt texture set, or -1 for a floor drawn in a flat colour.</returns>
    public int FloorStyleAt(int x, int y) => InFloor(x, y) && _cells[y * Width + x] is { Cell: DungeonCell.Floor, Style: >= 0 } tile ? tile.Style : -1;

    /// <summary>Gets the texture index of a wall edge, with unstyled masonry falling back to A.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side of the cell.</param>
    /// <returns>The zero-based index in the wall texture set.</returns>
    public int WallStyleAt(int x, int y, Facing side) =>
        InFloor(x, y) && EdgeTile(x, y, side) is { Edge: DungeonEdge.Wall, Style: >= 0 } tile ? tile.Style : 0;

    /// <summary>Gets the appearance of the door on a cell's edge.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side of the cell.</param>
    /// <returns>The door's style, defaulting to the arch for one-way doors or edges without a style.</returns>
    public DungeonDoorStyle DoorStyleAt(int x, int y, Facing side) => InFloor(x, y) ? EdgeTile(x, y, side).Door : DungeonDoorStyle.Arched;

    /// <summary>Gives the tile of one side of a cell on the floor, in the edges grid.</summary>
    /// <param name="x">The column; the cell must be on the floor.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side.</param>
    /// <returns>The tile.</returns>
    private FloorTile EdgeTile(int x, int y, Facing side) => side switch
    {
        Facing.North => _edges[2 * y * _edgeWidth + 2 * x + 1],
        Facing.South => _edges[(2 * y + 2) * _edgeWidth + 2 * x + 1],
        Facing.West => _edges[(2 * y + 1) * _edgeWidth + 2 * x],
        _ => _edges[(2 * y + 1) * _edgeWidth + 2 * x + 2],
    };

    /// <summary>Tells what a cell's message says.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The message, which may be empty, or <see langword="null"/> if the cell has none.</returns>
    public string? MessageAt(int x, int y) => _messages.GetValueOrDefault((x, y));

    /// <summary>Tells whether a cell has a torch on the wall of a side.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side.</param>
    /// <returns><see langword="true"/> if the cell's notes put a torch on that side.</returns>
    public bool HasTorch(int x, int y, Facing side) =>
        _torches.TryGetValue((x, y), out string? sides) && sides.Contains(FloorOptions.Letter(side));

    /// <summary>
    /// How much each torch's light is scaled at this moment, from its <see cref="TorchSeed"/>; null for steady light. The
    /// scene sets it so that every torch flickers on its own and the walls it lights flicker with it.
    /// </summary>
    public Func<int, float>? TorchFlicker { get; set; }

    /// <summary>Tells one torch from another, to give each its own flicker.</summary>
    /// <param name="x">The column of the torch's cell.</param>
    /// <param name="y">The row of the torch's cell.</param>
    /// <param name="side">The side of the cell whose wall the torch is on.</param>
    /// <param name="slot">0 for a torch on a wall, 1 for the left torch of a door and 2 for its right torch.</param>
    /// <returns>A number that is the same for the same torch and scattered between different ones.</returns>
    public static int TorchSeed(int x, int y, Facing side, int slot)
    {
        uint h = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(((int)side * 4 + slot) * 83492791);
        h = (h ^ (h >> 15)) * 2246822519u;
        return (int)((h ^ (h >> 13)) & 0x7FFFFFFF);
    }

    /// <summary>How far, in cells, the light of a torch reaches.</summary>
    public const float LightReach = 3f;

    /// <summary>How far from the middle of its cell a torch stands, towards its wall, in cells.</summary>
    private const float TorchOffset = 0.45f;
    internal const float DoorTorchSpread = 0.445f;

    /// <summary>How far along a ray of light, in cells, the check for a wall steps.</summary>
    private const float LightStep = 0.05f;

    /// <summary>
    /// Tells how brightly the torches light a point of the floor: each torch adds a light that is full at the torch and
    /// fades to nothing <see cref="LightReach"/> cells away. Walls, doors and rock stop it: a torch lights a point only
    /// if a straight line from the torch to it crosses nothing but open edges.
    /// </summary>
    /// <param name="x">The point's place across, in cells, where the middle of the first cell is 0.5.</param>
    /// <param name="y">The point's place down, in cells.</param>
    /// <returns>The light from 0 (dark) to 1 (as bright as the torch itself).</returns>
    public float LightAt(float x, float y)
    {
        float light = 0;
        foreach (((int cellX, int cellY), string sides) in _torches)
        {
            foreach (char letter in sides)
            {
                (float dx, float dy) = letter switch { 'N' => (0f, -1f), 'E' => (1f, 0f), 'S' => (0f, 1f), _ => (-1f, 0f) };
                float torchX = cellX + 0.5f + dx * TorchOffset, torchY = cellY + 0.5f + dy * TorchOffset;
                AddLight(torchX, torchY, TorchSeed(cellX, cellY, FloorOptions.SideOf(letter)!.Value, 0));
            }
        }

        foreach ((float torchX, float torchY, int seed) in _doorLights)
            AddLight(torchX, torchY, seed);
        return MathF.Min(1, light);

        void AddLight(float torchX, float torchY, int seed)
        {
            float distance = MathF.Sqrt(MathF.Pow(x - torchX, 2) + MathF.Pow(y - torchY, 2));
            if (distance < LightReach && LightReaches(torchX, torchY, x, y))
                light += MathF.Pow(1 - distance / LightReach, 2) * (TorchFlicker?.Invoke(seed) ?? 1);
        }
    }

    /// <summary>Finds the hanging exit sign over a cell: every exit has one, and the entrance has one if it is set to.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The sign, or <see langword="null"/> for none.</returns>
    public HangingExitSign? ExitSignAt(int x, int y) =>
        _exitSigns.TryGetValue(new DungeonPoint(x, y), out HangingExitSign sign) ? sign : null;

    /// <summary>Tells whether walking onto a cell asks the party whether to return to town.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns><see langword="true"/> for an entrance that allows leaving.</returns>
    public bool OffersExit(int x, int y) => Start.AllowExit && (x, y) == (Start.X, Start.Y);

    /// <summary>Samples the red light of a lit exit sign, which stays in the sign's own cell.</summary>
    /// <param name="x">The point's place across the floor, in cells.</param>
    /// <param name="y">The point's place down the floor, in cells.</param>
    /// <param name="reach">The distance in cells from the sign at which the light would fade to zero.</param>
    /// <returns>The light, from zero to one.</returns>
    public float ExitLightAt(float x, float y, float reach)
    {
        int cellX = (int)MathF.Floor(x), cellY = (int)MathF.Floor(y);
        if (ExitSignAt(cellX, cellY) is not { Lit: true })
            return 0;

        float dx = x - (cellX + 0.5f), dy = y - (cellY + 0.5f);
        return Math.Max(0, 1 - MathF.Sqrt(dx * dx + dy * dy) / reach);
    }

    /// <summary>Tells whether a cell is a Darkness cell, which has no light of its own and shows only what torches light.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns><see langword="true"/> if the cell is <see cref="DungeonCell.DarkFloor"/>.</returns>
    public bool IsDark(int x, int y) => CellAt(x, y) == DungeonCell.DarkFloor;

    /// <summary>Walks a straight line in small steps and fails on the first edge between cells that light does not pass.</summary>
    /// <param name="fromX">Where the line starts across, in cells.</param>
    /// <param name="fromY">Where the line starts down, in cells.</param>
    /// <param name="toX">Where the line ends across, in cells.</param>
    /// <param name="toY">Where the line ends down, in cells.</param>
    /// <returns><see langword="true"/> if the light gets from one end to the other.</returns>
    private bool LightReaches(float fromX, float fromY, float toX, float toY)
    {
        float length = MathF.Sqrt(MathF.Pow(toX - fromX, 2) + MathF.Pow(toY - fromY, 2));
        int steps = Math.Max(1, (int)MathF.Ceiling(length / LightStep));
        int cellX = (int)MathF.Floor(fromX), cellY = (int)MathF.Floor(fromY);
        for (int step = 1; step <= steps; step++)
        {
            float t = step / (float)steps;
            int nextX = (int)MathF.Floor(fromX + (toX - fromX) * t), nextY = (int)MathF.Floor(fromY + (toY - fromY) * t);
            if (nextX == cellX && nextY == cellY)
                continue;

            Facing sideX = nextX > cellX ? Facing.East : Facing.West, sideY = nextY > cellY ? Facing.South : Facing.North;
            if (nextX != cellX && nextY != cellY)
            {
                // Through a corner: it passes if either way round it is open.
                bool viaX = LightPasses(cellX, cellY, sideX) && LightPasses(nextX, cellY, sideY);
                bool viaY = LightPasses(cellX, cellY, sideY) && LightPasses(cellX, nextY, sideX);
                if (!viaX && !viaY)
                    return false;
            }
            else if (!LightPasses(cellX, cellY, nextX != cellX ? sideX : sideY))
            {
                return false;
            }

            (cellX, cellY) = (nextX, nextY);
        }

        return true;
    }

    /// <summary>Says whether light crosses one side of a cell: only an open edge into a cell that is not rock.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side.</param>
    /// <returns><see langword="true"/> if it does.</returns>
    private bool LightPasses(int x, int y, Facing side)
    {
        (int dx, int dy) = side switch { Facing.North => (0, -1), Facing.East => (1, 0), Facing.South => (0, 1), _ => (-1, 0) };
        return EdgeToward(x, y, side) == DungeonEdge.Open && InFloor(x + dx, y + dy) && CellAt(x + dx, y + dy) != DungeonCell.Rock;
    }

    /// <summary>The cells that have a message, with the message.</summary>
    public IEnumerable<((int X, int Y) Cell, string Text)> Messages => _messages.Select(entry => (entry.Key, entry.Value));

    /// <summary>
    /// Finds the side of a cell with a message that has its sign: the first side, in the order north, east, south, west,
    /// whose edge is a wall (the Dungeon Crawler Map Editor draws the sign on the same one).
    /// </summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The side, or <see langword="null"/> if the cell has no message or no wall, where the message is on a signpost.</returns>
    public Facing? MessageWall(int x, int y)
    {
        if (MessageAt(x, y) is null)
            return null;

        foreach (Facing side in Enum.GetValues<Facing>())
        {
            if (EdgeToward(x, y, side) == DungeonEdge.Wall)
                return side;
        }

        return null;
    }

    /// <summary>Tells whether a key opens a door: a key opens only the door it is linked to.</summary>
    /// <param name="keyCell">The cell the key lies on.</param>
    /// <param name="x">The column of a cell the door is on a side of.</param>
    /// <param name="y">The row of that cell.</param>
    /// <param name="side">The side of that cell the door is on.</param>
    /// <returns><see langword="true"/> if the key is linked to that door.</returns>
    public bool KeyOpens(DungeonPoint keyCell, int x, int y, Facing side) =>
        _locks.TryGetValue(DungeonEdgeMark.Of(x, y, side), out List<DungeonPoint>? keys) && keys.Contains(keyCell);

    /// <summary>Tells whether a door needs a key: some key is linked to it.</summary>
    /// <param name="x">The column of a cell the door is on a side of.</param>
    /// <param name="y">The row of that cell.</param>
    /// <param name="side">The side of that cell the door is on.</param>
    /// <returns><see langword="true"/> if the door is locked.</returns>
    public bool IsLocked(int x, int y, Facing side) => _locks.ContainsKey(DungeonEdgeMark.Of(x, y, side));

    /// <summary>The cells keys lie on, with the door each opens.</summary>
    public IEnumerable<(DungeonPoint Key, DungeonEdgeMark Door)> KeyLinks =>
        _locks.SelectMany(entry => entry.Value.Select(key => (key, entry.Key)));

    /// <summary>Tells whether the party can step from a cell to its neighbour.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="direction">The way the party steps.</param>
    /// <param name="keys">The cells of the keys the party holds, or <see langword="null"/> for none.</param>
    /// <returns>
    /// <see langword="true"/> if the edge is open, a door or a one-way door that opens that way, a locked door is opened by a
    /// held key, and the cell beyond is not rock.
    /// </returns>
    public bool CanStep(int x, int y, Facing direction, IReadOnlySet<DungeonPoint>? keys = null)
    {
        if (IsLocked(x, y, direction) && !(keys?.Any(key => KeyOpens(key, x, y, direction)) ?? false))
            return false;

        DungeonEdge edge = EdgeToward(x, y, direction);
        bool passes = edge is DungeonEdge.Open or DungeonEdge.Door || edge == DungeonEdges.OneWayToward(direction);
        (int nextX, int nextY) = new DungeonPosition(x, y, direction).Relative(1, 0);
        return passes && InFloor(nextX, nextY) && CellAt(nextX, nextY) != DungeonCell.Rock;
    }

    /// <summary>Finds the first cell of a kind, reading from the top left row by row.</summary>
    /// <param name="kind">The kind of cell.</param>
    /// <returns>Where it is, or <see langword="null"/> if the floor has none.</returns>
    public DungeonPoint? Find(DungeonCell kind)
    {
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                if (CellAt(x, y) == kind)
                    return new DungeonPoint(x, y);
            }
        }

        return null;
    }

    /// <summary>
    /// Works out where the party stands on arriving by a stair: on the floor's matching stair (the up stair when it came
    /// down, the down stair when it came up), or at the floor's start if it has none. It faces the start's way if it can
    /// step that way, and otherwise the first way it can step.
    /// </summary>
    /// <param name="stair">The stair the party arrives on: <see cref="DungeonCell.UpStairs"/> or <see cref="DungeonCell.DownStairs"/>.</param>
    /// <returns>The party's position.</returns>
    public DungeonPosition Arrive(DungeonCell stair)
    {
        DungeonPoint at = Find(stair) ?? new DungeonPoint(Start.X, Start.Y);
        Facing facing = CanStep(at.X, at.Y, Start.Facing)
            ? Start.Facing
            : Enum.GetValues<Facing>().Cast<Facing?>().FirstOrDefault(side => CanStep(at.X, at.Y, side!.Value)) ?? Start.Facing;
        return new DungeonPosition(at.X, at.Y, facing);
    }

    /// <summary>Finds where a cell sends the party. A warp works from both of its ends.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns>The cell the party arrives in, or <see langword="null"/> if the cell is not an end of a warp.</returns>
    public DungeonPoint? WarpFrom(int x, int y)
    {
        var here = new DungeonPoint(x, y);
        foreach (DungeonWarp warp in _warps)
        {
            if (warp.From == here)
                return warp.To;
            if (warp.To == here)
                return warp.From;
        }

        return null;
    }

    /// <summary>Says whether a cell is on the floor.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <returns><see langword="true"/> if it is.</returns>
    private bool InFloor(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
}
