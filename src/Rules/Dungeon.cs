// 261211_code
// 261211_documentation

namespace Dungine.Rules;

/// <summary>The four ways the party can face on a dungeon map. North is up the map, towards its first row.</summary>
internal enum Facing
{
    /// <summary>Up the map.</summary>
    North,
    /// <summary>To the right of the map.</summary>
    East,
    /// <summary>Down the map.</summary>
    South,
    /// <summary>To the left of the map.</summary>
    West,
}

/// <summary>Turns of a <see cref="Facing"/>, and the step of one cell it points along.</summary>
internal static class Facings
{
    /// <summary>Turns a way a number of quarter turns to the right.</summary>
    /// <param name="facing">The way.</param>
    /// <param name="quarters">The quarter turns to the right, from 0; 3 is a quarter turn to the left.</param>
    /// <returns>The way after the turn.</returns>
    public static Facing Turned(Facing facing, int quarters) => (Facing)(((int)facing + quarters) % 4);

    /// <summary>Gives the step of one cell along a way on the map.</summary>
    /// <param name="facing">The way.</param>
    /// <returns>The change of column and row: north is (0, -1), up the map.</returns>
    public static (int X, int Y) Step(Facing facing) => facing switch
    {
        Facing.North => (0, -1),
        Facing.East => (1, 0),
        Facing.South => (0, 1),
        _ => (-1, 0),
    };
}

/// <summary>A step or turn the party can make in the dungeon.</summary>
internal enum DungeonMove
{
    /// <summary>One cell ahead.</summary>
    Forward,
    /// <summary>One cell behind, still facing the same way.</summary>
    Back,
    /// <summary>One cell to the left, still facing the same way.</summary>
    StrafeLeft,
    /// <summary>One cell to the right, still facing the same way.</summary>
    StrafeRight,
    /// <summary>A quarter turn to the left, on the spot.</summary>
    TurnLeft,
    /// <summary>A quarter turn to the right, on the spot.</summary>
    TurnRight,
}

/// <summary>Where the party starts on a floor.</summary>
/// <param name="X">The column, counted from 0 at the left.</param>
/// <param name="Y">The row, counted from 0 at the top.</param>
/// <param name="Facing">The way the party faces.</param>
/// <param name="AllowExit">Whether the party, walking back onto the square, is asked whether to return to town.</param>
/// <param name="ExitSign">Whether the hanging exit sign is over the square.</param>
/// <param name="ExitSignLit">Whether that sign gives its light.</param>
/// <param name="ExitSignSwing">Whether that sign swings.</param>
internal sealed record DungeonStart(int X, int Y, Facing Facing, bool AllowExit = false, bool ExitSign = false,
    bool ExitSignLit = false, bool ExitSignSwing = false);

/// <summary>The settings of a floor's entrance that are simply on or off, in the order the map editor lists them.</summary>
internal enum EntranceSetting
{
    /// <summary><see cref="DungeonStart.AllowExit"/>.</summary>
    AllowExit,
    /// <summary><see cref="DungeonStart.ExitSign"/>.</summary>
    ExitSign,
    /// <summary><see cref="DungeonStart.ExitSignLit"/>.</summary>
    ExitSignLit,
    /// <summary><see cref="DungeonStart.ExitSignSwing"/>.</summary>
    ExitSignSwing,
}

/// <summary>A hanging exit sign over a square.</summary>
/// <param name="Lit">Whether it gives light.</param>
/// <param name="Swings">Whether it swings.</param>
internal readonly record struct HangingExitSign(bool Lit, bool Swings);

/// <summary>Where the party stands on a floor and which way it faces.</summary>
/// <param name="X">The column.</param>
/// <param name="Y">The row.</param>
/// <param name="Facing">The way the party faces.</param>
internal readonly record struct DungeonPosition(int X, int Y, Facing Facing)
{
    /// <summary>The cell a number of steps ahead of the party and to its side, as the party sees it.</summary>
    /// <param name="ahead">Cells ahead; 0 is the party's own row.</param>
    /// <param name="right">Cells to the right; negative is to the left.</param>
    /// <returns>The cell's column and row on the map.</returns>
    public (int X, int Y) Relative(int ahead, int right) => Facing switch
    {
        Facing.North => (X + right, Y - ahead),
        Facing.East => (X + ahead, Y + right),
        Facing.South => (X - right, Y + ahead),
        _ => (X - ahead, Y - right),
    };

    /// <summary>Makes a move, if the floor allows it. A turn always works; a step into a wall leaves the party where it is.</summary>
    /// <param name="floor">The floor.</param>
    /// <param name="move">The move.</param>
    /// <param name="keys">The cells of the keys the party holds, or <see langword="null"/> for none.</param>
    /// <returns>The new position, and whether a step was blocked by a wall, rock or a locked door.</returns>
    public (DungeonPosition Position, bool Blocked) Apply(DungeonFloor floor, DungeonMove move, IReadOnlySet<DungeonPoint>? keys = null)
    {
        if (move is DungeonMove.TurnLeft or DungeonMove.TurnRight)
        {
            int quarter = move == DungeonMove.TurnRight ? 1 : 3;
            return (this with { Facing = Facings.Turned(Facing, quarter) }, false);
        }

        Facing direction = move switch
        {
            DungeonMove.Forward => Facing,
            DungeonMove.Back => Facings.Turned(Facing, 2),
            DungeonMove.StrafeLeft => Facings.Turned(Facing, 3),
            _ => Facings.Turned(Facing, 1),
        };
        if (!floor.CanStep(X, Y, direction, keys))
            return (this, true);

        (int x, int y) = (this with { Facing = direction }).Relative(1, 0);
        return (this with { X = x, Y = y }, false);
    }
}
