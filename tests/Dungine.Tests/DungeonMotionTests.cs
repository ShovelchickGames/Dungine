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
    private static readonly DungeonMovementSettings Smooth = new(DungeonMovementMode.Smooth, 0.25f, 0.2f);
    private const float Near = 0.6f;

    [Fact]
    public void ForwardStepStartsAtTheOldSquareAndEndsAtTheNew()
    {
        var from = new DungeonPosition(5, 5, Facing.North);
        var to = new DungeonPosition(5, 4, Facing.North);
        DungeonMotion motion = DungeonMotion.For(from, to, DungeonMove.Forward, Smooth)!;

        (DungeonPosition origin, float forward, float lateral) = motion.StepPose(Near);
        Assert.Equal((from, 0f, 0f), (origin, forward, lateral));

        motion.Advance(1);
        Assert.True(motion.Finished);
        (origin, forward, lateral) = motion.StepPose(Near);
        Assert.Equal((to, 0f, 0f), (origin, forward, lateral));
    }

    [Fact]
    public void TheViewpointChangesSquareWhereItLeavesTheOldOne()
    {
        var from = new DungeonPosition(5, 5, Facing.East);
        var to = new DungeonPosition(6, 5, Facing.East);
        DungeonMotion motion = DungeonMotion.For(from, to, DungeonMove.Forward, Smooth)!;
        for (int i = 0; i < 100; i++)
        {
            motion.Advance(0.0025);
            (DungeonPosition origin, float forward, _) = motion.StepPose(Near);
            // The viewpoint is always inside the square the view is built from.
            Assert.InRange(forward, Near - 1, Near);
            Assert.True(origin == from || origin == to);
        }
    }

    [Theory]
    [InlineData(DungeonMove.Back, 5, 6)]
    [InlineData(DungeonMove.StrafeLeft, 4, 5)]
    [InlineData(DungeonMove.StrafeRight, 6, 5)]
    public void SidewaysAndBackwardStepsAreAnimatedToo(DungeonMove move, int x, int y)
    {
        var from = new DungeonPosition(5, 5, Facing.North);
        Assert.NotNull(DungeonMotion.For(from, from with { X = x, Y = y }, move, Smooth));
    }

    [Fact]
    public void AMoveThatDidNotHappenOrWentElsewhereIsNotAnimated()
    {
        var from = new DungeonPosition(5, 5, Facing.North);
        Assert.Null(DungeonMotion.For(from, from, DungeonMove.Forward, Smooth));
        Assert.Null(DungeonMotion.For(from, from with { X = 9, Y = 9 }, DungeonMove.Forward, Smooth));
        Assert.Null(DungeonMotion.For(from, from with { Y = 4, Facing = Facing.East }, DungeonMove.Forward, Smooth));
    }

    [Fact]
    public void ATurnSwingsAQuarterTheRightWay()
    {
        var from = new DungeonPosition(2, 2, Facing.North);
        DungeonMotion right = DungeonMotion.For(from, from with { Facing = Facing.East }, DungeonMove.TurnRight, Smooth)!;
        DungeonMotion left = DungeonMotion.For(from, from with { Facing = Facing.West }, DungeonMove.TurnLeft, Smooth)!;
        Assert.True(right.IsTurn);
        Assert.Equal(0, right.TurnRadians);
        right.Advance(1);
        left.Advance(1);
        Assert.Equal(MathF.PI / 2, right.TurnRadians, 4);
        Assert.Equal(-MathF.PI / 2, left.TurnRadians, 4);
        Assert.Null(DungeonMotion.For(from, from with { Facing = Facing.South }, DungeonMove.TurnRight, Smooth));
    }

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

    [Fact]
    public void MidTurnTheLeftOfTheViewIsOldAndTheRightIsNewWhenTurningRight()
    {
        const float width = 800, focal = 300;
        Assert.False(DungeonMotion.Column(0, width, focal, MathF.PI / 4).UseNew);
        Assert.True(DungeonMotion.Column(width, width, focal, MathF.PI / 4).UseNew);
    }

    [Fact]
    public void TheMovementSettingsDefaultToStepsAndAreChecked()
    {
        Assert.Equal(DungeonMovementMode.Step, DungeonMovementSettings.Default.Mode);
        Assert.Throws<InvalidDataException>(() => new DungeonMovementSettings(DungeonMovementMode.Smooth, 0, 0.2f).Validate("x.json"));
        Smooth.Validate("x.json");
    }
}
