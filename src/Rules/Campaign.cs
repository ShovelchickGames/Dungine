// 261211_code
// 261211_documentation

namespace Dungine.Rules;

/// <summary>Which opponent is being fought, as the battles go by.</summary>
/// <param name="opponents">How many opponents there are.</param>
/// <param name="rules">What follows each battle.</param>
internal sealed class Campaign(int opponents, CampaignRules rules)
{
    /// <summary>The current opponent, counting from zero.</summary>
    public int Opponent { get; private set; }

    /// <summary>Whether the battle's end leads on to a further opponent.</summary>
    /// <param name="winner">Who won.</param>
    public bool HasNextBattle(Side winner) => After(winner) > Opponent;

    /// <summary>Moves to whoever is fought after this battle.</summary>
    /// <param name="winner">Who won.</param>
    public void Finish(Side winner) => Opponent = After(winner);

    /// <summary>Works out whom the campaign moves to after a battle, by the campaign's rules for a win, a loss and the final win.</summary>
    /// <param name="winner">Who won the battle.</param>
    /// <returns>The index of the next opponent: the next one, the same one again, or the first.</returns>
    private int After(Side winner)
    {
        CampaignStep step = winner != Side.Player ? rules.AfterLoss
            : Opponent + 1 < opponents ? rules.AfterWin
            : rules.AfterFinalWin;
        return step switch
        {
            CampaignStep.Next => Opponent + 1,
            CampaignStep.Repeat => Opponent,
            _ => 0,
        };
    }
}
