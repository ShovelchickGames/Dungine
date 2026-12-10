// 261208_code
// 261208_documentation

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
}

/// <summary>What a designer has noted about one cell of a dungeon floor, besides its kind: only the things that are set are written.</summary>
/// <param name="X">The column, counted from 0 at the left.</param>
/// <param name="Y">The row, counted from 0 at the top.</param>
/// <param name="MagicSeal">Whether the cell has a magic seal.</param>
/// <param name="Message">The words shown when the party arrives, or <see langword="null"/> for none.</param>
/// <param name="Comment">A note for the designer, never shown to the player, or <see langword="null"/>.</param>
/// <param name="Key">The name an older editor gave a key. It is only read so older floors still load; it is ignored and never written.</param>
/// <param name="Rotator">Which way a turn table spins, <c>CW</c> or <c>CCW</c>, or <see langword="null"/>.</param>
/// <param name="Combat">The mob the party meets here, a mob's folder name or <c>Random</c>, or <see langword="null"/> for no combat.</param>
/// <param name="SpecialEvent">Whether a special event happens here.</param>
/// <param name="Torches">The sides of the cell that have a torch on the wall, as letters in the order <c>NESW</c> (such as <c>NE</c>), or <see langword="null"/> for none.</param>
/// <param name="KeyDoor">For a key cell, the door the key opens, or <see langword="null"/> for a key that opens nothing.</param>
internal sealed record DungeonCellNotes(
    int X, int Y, bool MagicSeal = false, string? Message = null, string? Comment = null, string? Key = null,
    string? Rotator = null, string? Combat = null, bool SpecialEvent = false, string? Torches = null, DungeonEdgeMark? KeyDoor = null);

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

    /// <summary>A light source: a torch on the wall of a side; add <c>:N</c>, <c>:E</c>, <c>:S</c> or <c>:W</c>. Any of the sides can be on together.</summary>
    public const string LightSource = "light";

    /// <summary>Finds the side a light-source option names.</summary>
    /// <param name="option">An option name.</param>
    /// <returns>The side, or <see langword="null"/> if the option is not <c>light:N</c>, <c>light:E</c>, <c>light:S</c> or <c>light:W</c>.</returns>
    public static Facing? TorchSide(string option)
    {
        string[] parts = option.Split(':');
        if (parts.Length != 2 || parts[0] != LightSource || parts[1].Length != 1)
            return null;

        int index = "NESW".IndexOf(parts[1][0]);
        return index < 0 ? null : (Facing)index;
    }

    /// <summary>Turns a side's torch on or off in a set of torches.</summary>
    /// <param name="torches">The sides that have one now, as letters.</param>
    /// <param name="side">The side to flip.</param>
    /// <returns>The new set, in the order <c>NESW</c>.</returns>
    public static string FlipTorch(string torches, Facing side) =>
        new([.. "NESW".Where(letter => torches.Contains(letter) != (letter == Letter(side)))]);

    /// <summary>The letter that names a side in a door option.</summary>
    /// <param name="side">The side.</param>
    /// <returns><c>N</c>, <c>E</c>, <c>S</c> or <c>W</c>.</returns>
    public static char Letter(Facing side) => "NESW"[(int)side];

    /// <summary>Makes the name of a door option for a side.</summary>
    /// <param name="kind">One of the door option names.</param>
    /// <param name="side">The side.</param>
    /// <returns>The option, such as <c>door:N</c>.</returns>
    public static string ForSide(string kind, Facing side) => $"{kind}:{Letter(side)}";
}

/// <summary>
/// A dungeon floor being edited: its map, hidden doors and the things noted on its cells, which can be changed one
/// option at a time and written back as a floor file. It needs nothing but the data, so it is tested without a screen.
/// </summary>
internal sealed class FloorEditor
{
    private const char WallEdge = '#';
    private const char OpenEdge = ' ';

    private readonly char[][] _map;
    private readonly HashSet<DungeonEdgeMark> _hidden;
    private readonly Dictionary<(int X, int Y), CellMarks> _marks = [];
    private readonly DungeonFloorFile _source;
    private DungeonStart _start;

    private FloorEditor(DungeonFloorFile source)
    {
        _source = source;
        _start = source.Start;
        _map = [.. source.Map.Select(row => row.ToCharArray())];
        _hidden = [.. source.Hidden ?? []];
        foreach (DungeonCellNotes note in source.Notes ?? [])
        {
            CellMarks marks = MarksFor(note.X, note.Y);
            marks.MagicSeal = note.MagicSeal;
            marks.Message = note.Message;
            marks.Comment = note.Comment;
            marks.KeyDoor = note.KeyDoor;
            marks.Rotator = note.Rotator;
            marks.Combat = note.Combat;
            marks.SpecialEvent = note.SpecialEvent;
            marks.Torches = new([.. "NESW".Where(letter => note.Torches?.Contains(letter) == true)]);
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
        foreach (DungeonWarp warp in source.Warps ?? [])
        {
            if (warp.From != warp.To && MarksAt(warp.From.X, warp.From.Y)?.Partner is null && MarksAt(warp.To.X, warp.To.Y)?.Partner is null)
            {
                MarksFor(warp.From.X, warp.From.Y).Partner = warp.To;
                MarksFor(warp.To.X, warp.To.Y).Partner = warp.From;
            }
        }
    }

    /// <summary>Makes an editor for a floor file that has been checked.</summary>
    /// <param name="file">The floor.</param>
    /// <returns>The editor, holding a copy; the file is not changed.</returns>
    public static FloorEditor From(DungeonFloorFile file) => new(file);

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
    public DungeonCell CellAt(int x, int y) => InFloor(x, y) ? DungeonFloorFile.Cells[_map[2 * y + 1][2 * x + 1]] : DungeonCell.Rock;

    /// <summary>Tells what lies on one side of a cell.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side.</param>
    /// <returns>The kind of edge, ignoring whether it is hidden.</returns>
    public DungeonEdge EdgeAt(int x, int y, Facing side) => DungeonFloorFile.Edges[_map[EdgeRow(y, side)][EdgeColumn(x, side)]];

    /// <summary>Says whether the door on one side of a cell is hidden.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side.</param>
    /// <returns><see langword="true"/> if the edge is marked hidden.</returns>
    public bool IsHidden(int x, int y, Facing side) => _hidden.Contains(Mark(x, y, side));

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

        MarksFor(x, y).KeyDoor = Mark(doorX, doorY, side);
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

    /// <summary>Changes the appearance of a visible two-way door on an edge.</summary>
    /// <param name="x">The column.</param>
    /// <param name="y">The row.</param>
    /// <param name="side">The side of the cell.</param>
    /// <param name="style">The style to apply.</param>
    public void SetDoorStyle(int x, int y, Facing side, DungeonDoorStyle style)
    {
        if (InFloor(x, y) && EdgeAt(x, y, side) == DungeonEdge.Door && !IsHidden(x, y, side))
            _map[EdgeRow(y, side)][EdgeColumn(x, side)] = (char)style;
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
    public bool Toggle(string option, int x, int y, DungeonDoorStyle doorStyle = DungeonDoorStyle.Arched)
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
        || CellAt(x, y) == DungeonCell.Floor && (MarksAt(x, y)?.IsEmpty ?? true)
        && Enum.GetValues<Facing>().All(side => EdgeAt(x, y, side) == DungeonFloorFile.Edges[BlankEdge(x, y, side)] && !IsHidden(x, y, side));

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
        SetCell(x, y, DungeonCell.Floor);
        foreach (Facing side in Enum.GetValues<Facing>())
        {
            char blank = BlankEdge(x, y, side);
            if (EdgeAt(x, y, side) == DungeonFloorFile.Edges[blank] && !IsHidden(x, y, side))
                continue;

            _map[EdgeRow(y, side)][EdgeColumn(x, side)] = blank;
            _hidden.Remove(Mark(x, y, side));
            UnlinkDoor(Mark(x, y, side));
        }
    }

    // What a side of a square is on a blank floor, once the square itself is open.
    private char BlankEdge(int x, int y, Facing side)
    {
        (int nextX, int nextY) = new DungeonPosition(x, y, side).Relative(1, 0);
        return !InFloor(nextX, nextY) || CellAt(nextX, nextY) == DungeonCell.Rock ? WallEdge : OpenEdge;
    }

    /// <summary>Keeps the wall styles assigned when the floor was written successfully.</summary>
    /// <param name="saved">The saved floor, whose map now includes wall style characters.</param>
    internal void AcceptSavedMap(DungeonFloorFile saved)
    {
        for (int row = 0; row < _map.Length; row++)
            saved.Map[row].CopyTo(0, _map[row], 0, _map[row].Length);
    }

    /// <summary>Writes the floor, with its edits, as a floor file.</summary>
    /// <returns>
    /// The file. Its warps are the teleporters: one for each pair of joined cells, the cell that comes first (row, then
    /// column) as <c>from</c>.
    /// </returns>
    public DungeonFloorFile ToFile()
    {
        DungeonWarp[] warps = [.. _marks
            .Where(entry => entry.Value.Partner is { } partner && (entry.Key.Y, entry.Key.X).CompareTo((partner.Y, partner.X)) < 0)
            .OrderBy(entry => entry.Key.Y).ThenBy(entry => entry.Key.X)
            .Select(entry => new DungeonWarp(new DungeonPoint(entry.Key.X, entry.Key.Y), entry.Value.Partner!.Value))];
        DungeonCellNotes[] notes = [.. _marks
            .Where(entry => entry.Value.MagicSeal || entry.Value.Message is not null || entry.Value.Comment is not null
                || entry.Value.KeyDoor is not null || entry.Value.Rotator is not null || entry.Value.Combat is not null
                || entry.Value.SpecialEvent || entry.Value.Torches.Length > 0)
            .OrderBy(entry => entry.Key.Y).ThenBy(entry => entry.Key.X)
            .Select(entry => new DungeonCellNotes(entry.Key.X, entry.Key.Y, entry.Value.MagicSeal, entry.Value.Message,
                entry.Value.Comment, null, entry.Value.Rotator,
                entry.Value.Combat, entry.Value.SpecialEvent, entry.Value.Torches.Length == 0 ? null : entry.Value.Torches, entry.Value.KeyDoor))];
        DungeonEdgeMark[] hidden = [.. _hidden.OrderBy(mark => mark.Y).ThenBy(mark => mark.X).ThenBy(mark => mark.Side)];
        return _source with
        {
            Start = _start,
            Map = [.. _map.Select(row => new string(row))],
            Warps = warps.Length == 0 ? null : warps,
            Notes = notes.Length == 0 ? null : notes,
            Hidden = hidden.Length == 0 ? null : hidden,
        };
    }

    private static int EdgeRow(int y, Facing side) => side switch
    {
        Facing.North => 2 * y,
        Facing.South => 2 * y + 2,
        _ => 2 * y + 1,
    };

    private static int EdgeColumn(int x, Facing side) => side switch
    {
        Facing.West => 2 * x,
        Facing.East => 2 * x + 2,
        _ => 2 * x + 1,
    };

    // An edge is named by the cell it is north or west of, so a cell's south edge is the next cell's north edge.
    private static DungeonEdgeMark Mark(int x, int y, Facing side) => DungeonEdgeMark.Of(x, y, side);

    private static char OneWayCharacter(Facing side) => DungeonFloorFile.Edges.First(
        edge => edge.Value == side switch
        {
            Facing.North => DungeonEdge.OneWayNorth,
            Facing.East => DungeonEdge.OneWayEast,
            Facing.South => DungeonEdge.OneWaySouth,
            _ => DungeonEdge.OneWayWest,
        }).Key;

    private CellMarks MarksFor(int x, int y)
    {
        if (!_marks.TryGetValue((x, y), out CellMarks? marks))
            _marks[(x, y)] = marks = new CellMarks();

        return marks;
    }

    // Forgets a cell's marks once none is left, so a cell that was only looked at is not written.
    private void Drop(int x, int y)
    {
        if (_marks.TryGetValue((x, y), out CellMarks? marks) && marks.IsEmpty)
            _marks.Remove((x, y));
    }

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
            FloorOptions.VisibleOneWay => EdgeMatchesOneWay(edge, side) && !hidden,
            _ => EdgeMatchesOneWay(edge, side) && hidden,
        };
    }

    private static bool EdgeMatchesOneWay(DungeonEdge edge, Facing side) => edge == side switch
    {
        Facing.North => DungeonEdge.OneWayNorth,
        Facing.East => DungeonEdge.OneWayEast,
        Facing.South => DungeonEdge.OneWaySouth,
        _ => DungeonEdge.OneWayWest,
    };

    private static bool TryParseDoor(string option, out string kind, out Facing side)
    {
        kind = "";
        side = Facing.North;
        string[] parts = option.Split(':');
        if (parts.Length != 2 || parts[1].Length != 1
            || parts[0] is not (FloorOptions.VisibleDoor or FloorOptions.HiddenDoor or FloorOptions.VisibleOneWay or FloorOptions.HiddenOneWay))
            return false;

        int index = "NESW".IndexOf(parts[1][0]);
        if (index < 0)
            return false;

        kind = parts[0];
        side = (Facing)index;
        return true;
    }

    // A door that is on is taken away and leaves a wall; otherwise the edge becomes the door, unless solid rock is beside it.
    private bool ToggleDoor(string option, int x, int y, bool on, DungeonDoorStyle style)
    {
        if (!TryParseDoor(option, out string kind, out Facing side))
            return false;

        DungeonEdgeMark mark = Mark(x, y, side);
        if (on)
        {
            _map[EdgeRow(y, side)][EdgeColumn(x, side)] = WallEdge;
            _hidden.Remove(mark);
            UnlinkDoor(mark);
            return true;
        }

        (int nextX, int nextY) = new DungeonPosition(x, y, side).Relative(1, 0);
        if (CellAt(x, y) == DungeonCell.Rock || InFloor(nextX, nextY) && CellAt(nextX, nextY) == DungeonCell.Rock)
            return false;

        bool oneWay = kind is FloorOptions.VisibleOneWay or FloorOptions.HiddenOneWay;
        _map[EdgeRow(y, side)][EdgeColumn(x, side)] = oneWay ? OneWayCharacter(side)
            : (char)(kind == FloorOptions.VisibleDoor ? style : DungeonDoorStyle.Arched);
        if (kind is FloorOptions.HiddenDoor or FloorOptions.HiddenOneWay)
            _hidden.Add(mark);
        else
            _hidden.Remove(mark);

        return true;
    }

    // Sets the kind of a cell, or clears it to an open floor if it already is that kind (and turn direction).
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
                    _map[EdgeRow(y, side)][EdgeColumn(x, side)] = WallEdge;
                _hidden.Remove(Mark(x, y, side));
                UnlinkDoor(Mark(x, y, side));
            }

            Unpair(x, y);
            _marks.Remove((x, y));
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

    // A floor that has dirt in it gets dirt in the cells that become open floor, so it stays of a piece.
    private void SetCell(int x, int y, DungeonCell kind) =>
        _map[2 * y + 1][2 * x + 1] = kind == DungeonCell.Floor && _map.Any(row => row.Any(DungeonFloorFile.IsDirt))
            ? DungeonFloorFile.RandomDirt()
            : DungeonFloorFile.Cells.First(cell => cell.Value == kind).Key;

    // A door that goes away takes its keys' links with it.
    private void UnlinkDoor(DungeonEdgeMark door)
    {
        foreach (((int X, int Y) at, CellMarks marks) in _marks.Select(entry => (entry.Key, entry.Value)).ToList())
        {
            if (marks.KeyDoor == door)
            {
                marks.KeyDoor = null;
                Drop(at.X, at.Y);
            }
        }
    }

    // Cuts a cell's teleporter, so neither end has one any more.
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
