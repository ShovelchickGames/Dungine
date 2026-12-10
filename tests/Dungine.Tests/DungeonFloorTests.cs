// 261208_code
// 261208_documentation

using Dungine.Data;
using Dungine.Rules;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests the dungeon floor format.</summary>
public class DungeonFloorTests
{
    // A floor two cells wide and one high, with a door between the cells unless the rows say otherwise.
    private static DungeonFloorFile Small(params string[] map) =>
        new(1, "Small", "In.", new DungeonStart(0, 0, Facing.North), 2, 1, map.Length == 0 ? ["+#+#+", "# d #", "+#+#+"] : map);

    /// <summary>A floor over the largest size, either way, is refused, naming the file; one at that size is not.</summary>
    [Theory]
    [InlineData(32, 32, true)]
    [InlineData(33, 32, false)]
    [InlineData(32, 33, false)]
    public void FloorsOverTheLargestSizeAreRefused(int width, int height, bool allowed)
    {
        DungeonFloorFile floor = FloorLibrary.Blank(1, "Big", width, height);

        if (allowed)
            floor.Validate("Floor.json", new DungeonLimits(32, 99));
        else
            Assert.Contains("Floor.json", Assert.Throws<InvalidDataException>(() => floor.Validate("Floor.json", new DungeonLimits(32, 99))).Message);
    }

    /// <summary>One-way doors pass the party only one way.</summary>
    [Fact]
    public void OneWayDoorsPassOneWay()
    {
        DungeonFloor floor = Small("+#+#+", "# > #", "+#+#+").Validate("test");

        Assert.True(floor.CanStep(0, 0, Facing.East));
        Assert.False(floor.CanStep(1, 0, Facing.West));
    }

    /// <summary>A badly shaped or badly drawn floor is refused, naming the file.</summary>
    [Theory]
    [InlineData("+#+#+", "# d #")]               // a row is missing
    [InlineData("+#+#+", "# d ##", "+#+#+")]     // a row is too long
    [InlineData("+#+#+", "# x #", "+#+#+")]      // an edge the format does not know
    [InlineData("+#+#+", "#?d #", "+#+#+")]      // a cell the format does not know
    [InlineData("+#+#+", "  d #", "+#+#+")]      // an open outer edge, at the left
    [InlineData("+#+#+", "# d #", "+#+ +")]      // an open outer edge, below
    [InlineData("+#+#+", "# d #", "+#-#+")]      // a corner that is not '+'
    public void BadFloorsAreRefused(params string[] map)
    {
        var error = Assert.Throws<InvalidDataException>(() => Small(map).Validate("Floor.json"));

        Assert.Contains("Floor.json", error.Message);
    }

    /// <summary>Rock must be walled in, and warps must land on cells on the floor that are not rock.</summary>
    [Fact]
    public void RockAndWarpsAreChecked()
    {
        Assert.Contains("rock", Assert.Throws<InvalidDataException>(() =>
            Small("+#+#+", "# d##", "+#+#+").Validate("Floor.json")).Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("rock", Assert.Throws<InvalidDataException>(() =>
            (Small("+#+#+", "### #", "+#+#+") with { Warps = [new(new(1, 0), new(0, 0))] })
                .Validate("Floor.json")).Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("off the floor", Assert.Throws<InvalidDataException>(() =>
            (Small() with { Warps = [new(new(0, 0), new(5, 0))] }).Validate("Floor.json")).Message);
    }

    /// <summary>A warp sends the party from either of its ends to the other, and a warp from a cell to itself is refused.</summary>
    [Fact]
    public void WarpsWorkFromBothEnds()
    {
        DungeonFloor floor = (Small() with { Warps = [new(new(0, 0), new(1, 0))] }).Validate("test");

        Assert.Equal(new DungeonPoint(1, 0), floor.WarpFrom(0, 0));
        Assert.Equal(new DungeonPoint(0, 0), floor.WarpFrom(1, 0));
        Assert.Null(floor.WarpFrom(2, 0));
        Assert.Contains("itself", Assert.Throws<InvalidDataException>(() =>
            (Small() with { Warps = [new(new(0, 0), new(0, 0))] }).Validate("Floor.json")).Message);
    }

    /// <summary>Arriving by a stair puts the party on the matching stair facing a way it can step, or at the start if there is none.</summary>
    [Fact]
    public void ArrivingByStairsFindsTheMatchingStairOrTheStart()
    {
        DungeonFloor stairs = Small("+#+#+", "#U D#", "+#+#+").Validate("test");

        foreach (DungeonCell stair in new[] { DungeonCell.UpStairs, DungeonCell.DownStairs })
        {
            DungeonPosition arrival = stairs.Arrive(stair);
            Assert.Equal(stair, stairs.CellAt(arrival.X, arrival.Y));
            Assert.True(stairs.CanStep(arrival.X, arrival.Y, arrival.Facing));
        }

        DungeonFloor none = Small("+#+#+", "#   #", "+#+#+").Validate("test");
        DungeonPosition landing = none.Arrive(DungeonCell.UpStairs);
        Assert.Equal((none.Start.X, none.Start.Y), (landing.X, landing.Y));
    }

    /// <summary>A new blank floor has dirt in every cell, in more than one style, and still loads as open floor.</summary>
    [Fact]
    public void ABlankFloorIsFilledWithDirt()
    {
        DungeonFloorFile blank = FloorLibrary.Blank(1, "Dirt", 16, 16);
        DungeonFloor floor = blank.Validate("test");
        var styles = new HashSet<int>();

        for (int y = 0; y < 16; y++)
        {
            for (int x = 0; x < 16; x++)
            {
                Assert.Equal(DungeonCell.Floor, floor.CellAt(x, y));
                Assert.InRange(floor.FloorStyleAt(x, y), 0, DungeonFloorFile.DirtStyleCount - 1);
                styles.Add(floor.FloorStyleAt(x, y));
            }
        }

        Assert.True(styles.Count > 1);
    }

    /// <summary>A plain open floor has no dirt style, and the floor survives being written and read again.</summary>
    [Fact]
    public void PlainFloorHasNoDirtStyle()
    {
        Assert.Equal(-1, Small("+#+#+", "#   #", "+#+#+").Validate("test").FloorStyleAt(0, 0));
        DungeonFloorFile dirt = FloorLibrary.Blank(1, "Dirt", 3, 3);
        var options = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
        options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        Assert.Equal(dirt.Map, System.Text.Json.JsonSerializer.Deserialize<DungeonFloorFile>(dirt.ToJson(), options)!.Map);
    }
}
