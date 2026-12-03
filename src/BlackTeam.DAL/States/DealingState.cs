using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Enums;

namespace BlackTeam.DAL.States;

public sealed class DealingState : RoundState
{
    public override RoundStatus Status => RoundStatus.Dealing;

    public override RoundState DealInitialCards(GameRound round, Func<Card> draw)
    {
        foreach (var hand in round.Hands)
        {
            hand.AddCard(draw());
            hand.AddCard(draw());
            hand.EvaluateInitial();
        }

        round.DealerCards.Add(draw());
        round.DealerCards.Add(draw());

        if (round.DealerIsBlackjack)
        {
            return new DealerTurnState();
        }

        if (!round.TryActivateFirstHand())
        {
            return new DealerTurnState();
        }

        return new PlayerTurnState();
    }
}