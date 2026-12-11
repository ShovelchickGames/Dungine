// 261211_code
// 261211_documentation

using Dungine.Data;
using Dungine.Scenes;
using Microsoft.Xna.Framework;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests where the colour circles go beside the player's portrait, and the settings they are read from.</summary>
public class ColorCircleTests
{
    private const float CentreRadius = 120;
    private const float DeckReach = 40;
    private const float ShardReach = 50;
    private const int Count = 6;

    private static ColorCircleRow Row(float buffer = 5, int shrink = 0, float centreRadius = CentreRadius) =>
        BoardGeometry.ColorCircles(centreRadius, buffer, shrink, spacing: 3, Count, DeckReach, ShardReach);

    /// <summary>The first and last circles sit the buffer away from the shards band and the deck box.</summary>
    [Theory]
    [InlineData(3)]
    [InlineData(5)]
    public void FirstAndLastCircleAreTheBufferAwayFromTheShardsBandAndTheDeckBox(float buffer)
    {
        ColorCircleRow row = Row(buffer);
        Vector2 portrait = Vector2.Zero;

        Vector2 first = row.CentreOf(portrait, 0, Count);
        Vector2 last = row.CentreOf(portrait, Count - 1, Count);

        // The first circle's right edge is the buffer left of the shards band's left end (x = -ShardReach), and the last
        // circle's bottom edge the buffer above the top of the deck box (y = -DeckReach).
        Assert.Equal(-ShardReach - buffer, first.X + row.Diameter / 2f, 0.01f);
        Assert.Equal(-DeckReach - buffer, last.Y + row.Diameter / 2f, 0.01f);
    }

    /// <summary>The circles are evenly spaced from the shards band down to the deck box.</summary>
    [Fact]
    public void CirclesAreEvenlySpacedFromTheShardsBandDownToTheDeckBox()
    {
        ColorCircleRow row = Row();

        float[] gaps = [.. Enumerable.Range(1, Count - 1).Select(index =>
            Vector2.Distance(row.CentreOf(Vector2.Zero, index - 1, Count), row.CentreOf(Vector2.Zero, index, Count)))];

        Assert.All(gaps, gap => Assert.Equal(gaps[0], gap, 0.01f));
        Assert.True(row.CentreOf(Vector2.Zero, 0, Count).Y < row.CentreOf(Vector2.Zero, Count - 1, Count).Y,
            "the first colour is nearest the shards counter, which is above the deck counter");
    }

    /// <summary>Shrinking takes that many pixels off the diameter.</summary>
    [Fact]
    public void ShrinkTakesThatManyPixelsOffTheDiameter()
    {
        Assert.Equal(Row(shrink: 0).Diameter - 2, Row(shrink: 2).Diameter);
    }

    /// <summary>The circles are centred on the given radius.</summary>
    [Fact]
    public void CirclesAreCentredOnTheGivenRadius()
    {
        ColorCircleRow row = Row(centreRadius: 90);

        Assert.Equal(90, row.CentreRadius, 0.01f);
        Assert.Equal(90, Vector2.Distance(Vector2.Zero, row.CentreOf(Vector2.Zero, 2, Count)), 0.01f);
    }

    /// <summary>A diameter is never less than one pixel.</summary>
    [Fact]
    public void ADiameterIsNeverLessThanOnePixel()
    {
        Assert.Equal(1, Row(shrink: 1000).Diameter);
    }

    /// <summary>Every circle colour has an entry in the portrait ring's colours.</summary>
    [Fact]
    public void EveryCircleColourHasAnEntryInThePortraitRingColours()
    {
        using var data = new GameData(TestAppData.Root);
        BoardSettings board = data.Load<BoardSettings>(BoardSettings.File);

        ShardColorCircles circles = board.Style.ShardColorCircles;

        Assert.All(circles.Colors, name => Assert.True(board.Style.PortraitRing.Colors.ContainsKey(name), name));
    }
}
