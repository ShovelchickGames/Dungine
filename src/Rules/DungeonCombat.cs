// 261208_code
// 261208_documentation

using Dungine.Data;

namespace Dungine.Rules;

/// <summary>Who the party fights on a combat square.</summary>
internal static class DungeonCombat
{
    /// <summary>Makes the opponent's side of the card game for a combat square.</summary>
    /// <param name="data">The loader for the AppData files.</param>
    /// <param name="mobsFolder">The folder inside AppData that holds one folder for each mob.</param>
    /// <param name="combat">What the square names: a mob's folder name, or <c>Random</c> for any mob.</param>
    /// <param name="random">Picks the mob of a <c>Random</c> square.</param>
    /// <returns>The mob's data file and portrait.</returns>
    /// <exception cref="InvalidDataException">No mob has that name, or there are no mobs.</exception>
    public static SideSettings Opponent(GameData data, string mobsFolder, string combat, Random random)
    {
        List<MobChoice> mobs = MobChoices.List(data, mobsFolder);
        if (combat != FloorOptions.RandomMob)
            mobs.RemoveAll(mob => mob.Id != combat);
        if (mobs.Count == 0)
            throw new InvalidDataException($"A combat square names \"{combat}\", and {mobsFolder} has no such mob.");

        string id = mobs[random.Next(mobs.Count)].Id;
        return new SideSettings($"{mobsFolder}/{id}/{id}.json", $"{mobsFolder}/{id}/{id}-Portrait.png");
    }
}
