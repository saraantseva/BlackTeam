using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Enums;

namespace BlackTeam.DAL.States;

public sealed class SettlingState : RoundState
{
    public override RoundStatus Status => RoundStatus.Settling;

    public override RoundState Settle(GameRound round)
    {
        var dealerValue = round.DealerValue;
        var dealerBj = round.DealerIsBlackjack;
        var dealerBust = round.DealerIsBusted;

        foreach (var hand in round.Hands)
        {
            var mainBet = hand.Bets.FirstOrDefault(b => b.Type == BetType.Main);
            if (mainBet == null) continue;

            switch (hand.Status)
            {
                case HandStatus.Surrendered:
                    mainBet.MarkSurrendered();
                    break;

                case HandStatus.Busted:
                    mainBet.MarkLost();
                    break;

                case HandStatus.Blackjack:
                    if (dealerBj) mainBet.MarkPushed();
                    else mainBet.MarkWon(round.Configuration.BlackjackPayout);
                    break;

                default:
                    if (dealerBust || hand.Value > dealerValue)
                        mainBet.MarkWon(1m);
                    else if (hand.Value < dealerValue)
                        mainBet.MarkLost();
                    else
                        mainBet.MarkPushed();
                    break;
            }

            SettleSideBets(round, hand, dealerBj, dealerBust);
            hand.MarkSettled();
        }

        round.MarkCompleted();
        return new CompletedState();
    }

    private static void SettleSideBets(GameRound round, Hand hand, bool dealerBj, bool dealerBust)
    {
        foreach (var bet in hand.Bets.Where(b => b.Type != BetType.Main))
        {
            switch (bet.Type)
            {
                case BetType.Insurance:
                    bet.MarkWon(dealerBj ? round.Configuration.InsurancePayout : 0m);
                    break;

                case BetType.SidePair:
                    var isPair = hand.Cards.ElementAt(0).Rank == hand.Cards.ElementAt(1).Rank;
                    bet.MarkWon(isPair ? 11m : 0m);
                    break;

                case BetType.SideOverUnder13:
                    var sum = hand.Cards.ElementAt(0).BaseValue + hand.Cards.ElementAt(1).BaseValue;
                    bet.MarkWon(sum != 13 ? 1m : 0m);
                    break;
            }
        }
    }
}