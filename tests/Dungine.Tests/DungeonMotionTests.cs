// 261211_code
// 261211_documentation

using Dungine.Data;
using Dungine.Rules;
using Dungine.Scenes;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests for smooth movement: which moves animate and where the view is on the way.</summary>
public class DungeonMotionTests
{
    private static readonly DungeonMovementSettings Smooth = new(0.25f, 0.2f);
    private const float Near = 0.6f;

    /// <summary>A forward step starts at the old square and ends at the new one.</summary>
    [Fact]
    public void ForwardStepStartsAtTheOldSquareAndEndsAtTheNew()
    {
        var start = new DungeonPosition(5, 5, Facing.North);
        var stop = new DungeonPosition(5, 4, Facing.North);
        DungeonMotion motion = DungeonMotion.For(start, stop, DungeonMove.Forward, Smooth)!;

        (DungeonPosition origin, float forward, float lateral) = motion.StepPose(Near);
        Assert.Equal((start, 0f, 0f), (origin, forward, lateral));

        motion.Advance(1);
        Assert.True(motion.Finished);
        (origin, forward, lateral) = motion.StepPose(Near);
        Assert.Equal((stop, 0f, 0f), (origin, forward, lateral));
    }

    /// <summary>The viewpoint changes square where it leaves the old one.</summary>
    [Fact]
    public void TheViewpointChangesSquareWhereItLeavesTheOldOne()
    {
        var start = new DungeonPosition(5, 5, Facing.East);
        var stop = new DungeonPosition(6, 5, Facing.East);
        DungeonMotion motion = DungeonMotion.For(start, stop, DungeonMove.Forward, Smooth)!;
        for (int i = 0; i < 100; i++)
        {
            motion.Advance(0.0025);
            (DungeonPosition origin, float forward, _) = motion.StepPose(Near);
            // The viewpoint is always inside the square the view is built from.
            Assert.InRange(forward, Near - 1, Near);
            Assert.True(origin == start || origin == stop);
        }
    }

    /// <summary>Sideways and backward steps are animated too.</summary>
    [Theory]
    [InlineData((int)DungeonMove.Back, 5, 6)]
    [InlineData((int)DungeonMove.StrafeLeft, 4, 5)]
    [InlineData((int)DungeonMove.StrafeRight, 6, 5)]
    public void SidewaysAndBackwardStepsAreAnimatedToo(int moveNumber, int x, int y)
    {
        var start = new DungeonPosition(5, 5, Facing.North);
        Assert.NotNull(DungeonMotion.For(start, start with { X = x, Y = y }, (DungeonMove)moveNumber, Smooth));
    }

    /// <summary>A move that did not happen, or went somewhere else, is not animated.</summary>
    [Fact]
    public void AMoveThatDidNotHappenOrWentElsewhereIsNotAnimated()
    {
        var start = new DungeonPosition(5, 5, Facing.North);
        Assert.Null(DungeonMotion.For(start, start, DungeonMove.Forward, Smooth));
        Assert.Null(DungeonMotion.For(start, start with { X = 9, Y = 9 }, DungeonMove.Forward, Smooth));
        Assert.Null(DungeonMotion.For(start, start with { Y = 4, Facing = Facing.East }, DungeonMove.Forward, Smooth));
    }

    /// <summary>A turn swings a quarter turn the right way.</summary>
    [Fact]
    public void ATurnSwingsAQuarterTheRightWay()
    {
        var start = new DungeonPosition(2, 2, Facing.North);
        DungeonMotion right = DungeonMotion.For(start, start with { Facing = Facing.East }, DungeonMove.TurnRight, Smooth)!;
        DungeonMotion left = DungeonMotion.For(start, start with { Facing = Facing.West }, DungeonMove.TurnLeft, Smooth)!;
        Assert.True(right.IsTurn);
        Assert.Equal(0, right.TurnRadians);
        right.Advance(1);
        left.Advance(1);
        Assert.Equal(MathF.PI / 2, right.TurnRadians, 4);
        Assert.Equal(-MathF.PI / 2, left.TurnRadians, 4);
        Assert.Null(DungeonMotion.For(start, start with { Facing = Facing.South }, DungeonMove.TurnRight, Smooth));
    }

    /// <summary>A turn shows the old view at the start and the new one at the end.</summary>
    [Fact]
    public void ATurnShowsTheOldViewAtTheStartAndTheNewOneAtTheEnd()
    {
        const float width = 800, focal = 300;
        (bool useNew, float sourceX, float scale) = DungeonMotion.Column(100, width, focal, 0);
        Assert.False(useNew);
        Assert.Equal(100, sourceX, 2);
        Assert.Equal(1, scale, 4);

        (useNew, sourceX, scale) = DungeonMotion.Column(100, width, focal, MathF.PI / 2);
        Assert.True(useNew);
        Assert.Equal(100, sourceX, 1);
        Assert.Equal(1, scale, 3);
    }

    /// <summary>Halfway through a right turn, the left of the view is the old view and the right is the new one.</summary>
    [Fact]
    public void MidTurnTheLeftOfTheViewIsOldAndTheRightIsNewWhenTurningRight()
    {
        const float width = 800, focal = 300;
        Assert.False(DungeonMotion.Column(0, width, focal, MathF.PI / 4).UseNew);
        Assert.True(DungeonMotion.Column(width, width, focal, MathF.PI / 4).UseNew);
    }

    /// <summary>The movement settings have defaults, and bad values are refused.</summary>
    [Fact]
    public void TheMovementSettingsHaveDefaultsAndAreChecked()
    {
        Assert.Equal(0.25f, DungeonMovementSettings.Default.StepSeconds);
        Assert.Throws<InvalidDataException>(() => new DungeonMovementSettings(0, 0.2f).Validate("x.json"));
        Smooth.Validate("x.json");
    }

    /// <summary>At a set frame rate, the view only changes that often.</summary>
    [Fact]
    public void AtASetFrameRateTheViewOnlyChangesThatOften()
    {
        var start = new DungeonPosition(5, 5, Facing.North);
        var stop = new DungeonPosition(5, 4, Facing.North);
        DungeonMotion motion = DungeonMotion.For(start, stop, DungeonMove.Forward, new DungeonMovementSettings(1, 0.2f), 4)!;
        motion.Advance(0.30);
        float first = motion.Progress;
        motion.Advance(0.15);
        Assert.Equal(first, motion.Progress);
        motion.Advance(0.15);
        Assert.NotEqual(first, motion.Progress);
        motion.Advance(1);
        Assert.Equal(1, motion.Progress);
    }
}
