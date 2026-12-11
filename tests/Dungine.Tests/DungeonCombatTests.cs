// 261210_code
// 261208_documentation

using Dungine.Data;
using Dungine.Rules;
using Xunit;

namespace Dungine.Tests;

/// <summary>Tests the opponents of the dungeon's combat squares.</summary>
public class DungeonCombatTests
{
    private static readonly string AppData = Path.Combine(AppContext.BaseDirectory, "AppData");
    private const string Mobs = "Actor/Mob";

    /// <summary>A floor tells which cells hold a combat, and what each names.</summary>
    [Fact]
    public void AFloorTellsItsCombatSquares()
    {
        DungeonFloor floor = new LegacyFloorFile(1, "Small", "In.", new DungeonStart(0, 0, Facing.North), 2, 1,
            ["+#+#+", "#   #", "+#+#+"], Notes: [new DungeonCellNotes(1, 0, Combat: "Rats")]).Validate("test");

        Assert.Equal("Rats", floor.CombatAt(1, 0));
        Assert.Null(floor.CombatAt(0, 0));
    }

    /// <summary>Every mob a square can name has a deck, a behavior and a portrait, so a fight with it can start.</summary>
    [Fact]
    public void EveryMobCanBeFought()
    {
        using var data = new GameData(AppData);
        GameRules rules = data.Load<GameRules>("Genre/CardBattle/Rules.json");
        CardSet library = data.LoadSets();

        foreach (MobChoice mob in MobChoices.List(data, Mobs))
        {
            SideSettings side = DungeonCombat.Opponent(data, Mobs, mob.Id, new Random(1));
            Assert.Equal($"{Mobs}/{mob.Id}/{mob.Id}.json", side.Character);
            Assert.True(File.Exists(data.AssetPath(side.Portrait)), side.Portrait);
            Assert.NotEmpty(data.LoadDeck(side, rules, library));
            Assert.NotNull(data.LoadBehavior(side));
        }
    }

    /// <summary>A random square picks among the mobs.</summary>
    [Fact]
    public void ARandomSquarePicksAMob()
    {
        using var data = new GameData(AppData);
        var random = new Random(1);

        var picked = Enumerable.Range(0, 20)
            .Select(_ => DungeonCombat.Opponent(data, Mobs, FloorOptions.RandomMob, random).Character)
            .ToHashSet();

        Assert.True(picked.Count > 1);
    }

    /// <summary>A square naming a mob that is not there is refused, naming it.</summary>
    [Fact]
    public void AnUnknownMobIsRefused()
    {
        using var data = new GameData(AppData);

        InvalidDataException error = Assert.Throws<InvalidDataException>(
            () => DungeonCombat.Opponent(data, Mobs, "Dragons", new Random(1)));

        Assert.Contains("Dragons", error.Message);
    }
}
