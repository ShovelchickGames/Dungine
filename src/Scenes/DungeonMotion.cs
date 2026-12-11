// 261211_code
// 261211_documentation

using Dungine.Data;
using Dungine.Rules;
using Microsoft.Xna.Framework;

namespace Dungine.Scenes;

/// <summary>
/// One animated step or quarter turn of the party in smooth movement. The party's place is settled at once, as in step
/// movement; this only works out what the view shows on the way from where the party was to where it is.
/// </summary>
internal sealed class DungeonMotion
{
    private readonly float _duration;
    private readonly int _ahead, _right, _framesPerSecond;
    private float _elapsed;

    /// <summary>Starts a motion; <see cref="For"/> makes one only for a clean step or turn.</summary>
    /// <param name="from">Where the party was.</param>
    /// <param name="to">Where the party is now.</param>
    /// <param name="move">The move it made.</param>
    /// <param name="duration">How long the motion takes, in seconds.</param>
    /// <param name="framesPerSecond">How many times a second the view changes along the way; 0 for every frame.</param>
    private DungeonMotion(DungeonPosition from, DungeonPosition to, DungeonMove move, float duration, int framesPerSecond)
    {
        _framesPerSecond = framesPerSecond;
        From = from;
        To = to;
        Move = move;
        _duration = duration;
        (_ahead, _right) = move switch
        {
            DungeonMove.Forward => (1, 0),
            DungeonMove.Back => (-1, 0),
            DungeonMove.StrafeLeft => (0, -1),
            DungeonMove.StrafeRight => (0, 1),
            _ => (0, 0),
        };
    }

    /// <summary>Where the party was.</summary>
    public DungeonPosition From { get; }

    /// <summary>Where the party is now.</summary>
    public DungeonPosition To { get; }

    /// <summary>The move being shown.</summary>
    public DungeonMove Move { get; }

    /// <summary>Whether this is a turn on the spot, not a step to another square.</summary>
    public bool IsTurn => Move is DungeonMove.TurnLeft or DungeonMove.TurnRight;

    /// <summary>Whether the motion has run its course.</summary>
    public bool Finished => _elapsed >= _duration;

    /// <summary>How far along the motion is, from 0 to 1, eased so it starts and ends gently.</summary>
    public float Progress
    {
        get
        {
            // At a set frame rate the view only changes that many times a second.
            float elapsed = _framesPerSecond > 0 && !Finished ? MathF.Floor(_elapsed * _framesPerSecond) / _framesPerSecond : _elapsed;
            float t = Math.Clamp(elapsed / _duration, 0, 1);
            return t * t * (3 - 2 * t);
        }
    }

    /// <summary>The angle the view has turned so far in radians, positive to the right; for a step it is 0.</summary>
    public float TurnRadians => Move switch
    {
        DungeonMove.TurnRight => MathHelper.PiOver2 * Progress,
        DungeonMove.TurnLeft => -MathHelper.PiOver2 * Progress,
        _ => 0,
    };

    /// <summary>Starts a motion for a move that has just been made.</summary>
    /// <param name="before">Where the party was.</param>
    /// <param name="after">Where it is now.</param>
    /// <param name="move">The move it made.</param>
    /// <param name="settings">How long a step and a turn take.</param>
    /// <param name="framesPerSecond">How many times a second the view changes along the way; 0 for every frame.</param>
    /// <returns>The motion, or <see langword="null"/> if the move was not one clean step or turn (it was blocked, or the party was sent elsewhere), which is shown at once.</returns>
    public static DungeonMotion? For(DungeonPosition before, DungeonPosition after, DungeonMove move, DungeonMovementSettings settings, int framesPerSecond = 0)
    {
        if (move is DungeonMove.TurnLeft or DungeonMove.TurnRight)
        {
            int quarter = move == DungeonMove.TurnRight ? 1 : 3;
            bool turned = after.X == before.X && after.Y == before.Y && after.Facing == Facings.Turned(before.Facing, quarter);
            return turned ? new DungeonMotion(before, after, move, settings.TurnSeconds, framesPerSecond) : null;
        }

        var motion = new DungeonMotion(before, after, move, settings.StepSeconds, framesPerSecond);
        (int x, int y) = before.Relative(motion._ahead, motion._right);
        return after.Facing == before.Facing && after.X == x && after.Y == y && (x != before.X || y != before.Y) ? motion : null;
    }

    /// <summary>Lets time pass.</summary>
    /// <param name="seconds">The time since the last update.</param>
    public void Advance(double seconds) => _elapsed += (float)seconds;

    /// <summary>
    /// Where the view is for a step: the square to build it from and how far ahead of and to the right of that square's
    /// usual viewpoint it is. The square is whichever the view is inside, so the walls are still drawn in the right order.
    /// </summary>
    /// <param name="near">The view's near distance, which sets where the viewpoint sits in its square.</param>
    /// <returns>The square and the offsets, in cells.</returns>
    public (DungeonPosition Origin, float Forward, float Lateral) StepPose(float near)
    {
        float forward = _ahead * Progress, lateral = _right * Progress;
        if (forward < near - 1 || forward > near || MathF.Abs(lateral) > 0.5f)
            return (To, forward - _ahead, lateral - _right);
        return (From, forward, lateral);
    }

    /// <summary>
    /// Where a column of the window shows its picture from while the view turns. A turn is drawn from two pictures, one
    /// facing the old way and one the new, each turned to the angle the view has reached.
    /// </summary>
    /// <param name="x">The column, in pixels from the view's left edge.</param>
    /// <param name="width">The view's width in pixels.</param>
    /// <param name="focal">The focal length in pixels.</param>
    /// <param name="radians">How far the view has turned, positive to the right.</param>
    /// <param name="useNew">Which picture to take it from, or <see langword="null"/> to take the one the turn has reached for this column.</param>
    /// <returns>Which picture, the column of it to show, and how much taller its things look there than at the window's column.</returns>
    public static (bool UseNew, float SourceX, float Scale) Column(float x, float width, float focal, float radians, bool? useNew = null)
    {
        float direction = radians >= 0 ? 1 : -1;
        float turned = MathF.Abs(radians);
        float across = MathF.Atan((x - width / 2) / focal);
        float half = MathF.Atan(width / 2 / focal);
        // The seam between the pictures sweeps from one edge of the window to the other as the turn goes on, always
        // where both pictures reach, so nothing jumps as the turn starts or ends.
        float seam = half * (1 - 2 * turned / MathHelper.PiOver2);
        float lowest = MathHelper.PiOver2 - half - turned, highest = half - turned;
        if (lowest <= highest)
            seam = Math.Clamp(seam, lowest, highest);
        bool fromNew = useNew ?? direction * across > seam;
        float oldAngle = across + radians;
        float angle = fromNew ? oldAngle - direction * MathHelper.PiOver2 : oldAngle;
        return (fromNew, width / 2 + focal * MathF.Tan(angle), MathF.Cos(angle) / MathF.Cos(across));
    }
}
