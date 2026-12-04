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
            var mainBets = hand.Bets.Where(b => b.Type == BetType.Main).ToList();
            if (mainBets.Count == 0) continue;

            foreach (var mainBet in mainBets)
            {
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
                            mainBet.MarkWon(2m);
                        else if (hand.Value < dealerValue)
                            mainBet.MarkLost();
                        else
                            mainBet.MarkPushed();
                        break;
                }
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
                    if (dealerBj) bet.MarkWon(round.Configuration.InsurancePayout);
                    else bet.MarkLost();
                    break;

                case BetType.SidePair:
                    var isPair = hand.Cards.ElementAt(0).Rank == hand.Cards.ElementAt(1).Rank;
                    if (isPair) bet.MarkWon(12m);
                    else bet.MarkLost();
                    break;

                case BetType.SideOverUnder13:
                    var sum = hand.Cards.ElementAt(0).BaseValue + hand.Cards.ElementAt(1).BaseValue;
                    if (sum != 13) bet.MarkWon(2m);
                    else bet.MarkLost();
                    break;
            }
        }
    }
}