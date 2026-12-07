using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;

namespace BlackTeam.BLL.States;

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
                        else mainBet.MarkWon(round.Rules.BlackjackTotalMultiplier);
                        break;

                    default:
                        if (dealerBj)
                            mainBet.MarkLost();
                        else if (dealerBust || hand.Value > dealerValue)
                            mainBet.MarkWon(2m);
                        else if (hand.Value < dealerValue)
                            mainBet.MarkLost();
                        else
                            mainBet.MarkPushed();
                        break;
                }
            }

            SettleSideBets(round, hand, dealerBj);
            hand.MarkSettled();
        }

        return new CompletedState();
    }

    private static void SettleSideBets(GameRound round, Hand hand, bool dealerBj)
    {
        foreach (var bet in hand.Bets.Where(b => b.Type != BetType.Main))
        {
            switch (bet.Type)
            {
                case BetType.Insurance:
                    if (dealerBj) bet.MarkWon(round.Rules.InsuranceTotalMultiplier);
                    else bet.MarkLost();
                    break;

                case BetType.SidePair:
                    if (hand.Cards.Count >= 2 && hand.Cards.ElementAt(0).Rank == hand.Cards.ElementAt(1).Rank)
                        bet.MarkWon(12m);
                    else
                        bet.MarkLost();
                    break;

                case BetType.SideOverUnder13:
                    if (hand.Cards.Count >= 2)
                    {
                        var sum = hand.Cards.ElementAt(0).BaseValue + hand.Cards.ElementAt(1).BaseValue;
                        if (sum != 13) bet.MarkWon(2m);
                        else bet.MarkLost();
                    }
                    else
                    {
                        bet.MarkLost();
                    }
                    break;

                case BetType.SideRoyalMatch:
                    if (hand.Cards.Count >= 2)
                    {
                        var c1 = hand.Cards.ElementAt(0);
                        var c2 = hand.Cards.ElementAt(1);
                        if (c1.Suit == c2.Suit)
                        {
                            var isKingQueen = (c1.Rank == Rank.King && c2.Rank == Rank.Queen) ||
                                              (c1.Rank == Rank.Queen && c2.Rank == Rank.King);
                            bet.MarkWon(isKingQueen ? 26m : 3.5m);
                        }
                        else
                        {
                            bet.MarkLost();
                        }
                    }
                    else
                    {
                        bet.MarkLost();
                    }
                    break;
            }
        }
    }
}