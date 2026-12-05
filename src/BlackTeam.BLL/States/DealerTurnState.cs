using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;

namespace BlackTeam.BLL.States;

public sealed class DealerTurnState : RoundState
{
    public override RoundStatus Status => RoundStatus.DealerTurn;

    public override RoundState PlayDealer(GameRound round, Func<Card> draw)
    {
        if (!round.DealerIsBlackjack)
        {
            while (ShouldDealerHit(round))
            {
                round.DealerCards.Add(draw());
            }
        }

        return new SettlingState();
    }

    private static bool ShouldDealerHit(GameRound round)
    {
        var value = round.DealerValue;
        if (value < 17) return true;

        if (value == 17 && round.Configuration.DealerHitsSoft17 && round.DealerIsSoft)
        {
            return true;
        }

        return false;
    }
}