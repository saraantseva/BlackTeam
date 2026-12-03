using BlackTeam.DAL.Enums;
using BlackTeam.DAL.Entities;

namespace BlackTeam.DAL.States;

public sealed class DealerTurnState : RoundState
{
    public override RoundStatus Status => RoundStatus.DealerTurn;

    public override RoundState PlayDealer(GameRound round, Func<Card> draw)
    {
        while (ShouldDealerHit(round))
            round.DealerCards.Add(draw());

        round.EvaluateDealerFinal();
        return new SettlingState();
    }

    private static bool ShouldDealerHit(GameRound round)
    {
        var value = round.DealerValue;
        if (value < 17) return true;
        if (value == 17 && round.Configuration.DealerHitsSoft17 && round.DealerIsSoft) return true;
        return false;
    }
}