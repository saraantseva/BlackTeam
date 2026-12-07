using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;

namespace BlackTeam.BLL.States;

public sealed class BettingState : RoundState
{
    public override RoundStatus Status => RoundStatus.Betting;

    public override RoundState Cancel(GameRound round) => new CancelledState();

    public override RoundState PlaceBet(GameRound round, Guid playerId, int seatIndex, decimal amount)
    {
        if (!round.Rules.IsBetWithinLimits(amount))
            throw new ArgumentOutOfRangeException(nameof(amount), "Bet out of table limits.");

        if (round.Hands.Any(h => h.PlayerId == playerId))
            throw new InvalidOperationException("Player has already placed a bet this round.");

        var hand = new Hand(round.Id, playerId, seatIndex, handIndex: 0);
        hand.AddBet(new Bet(hand.Id, playerId, BetType.Main, amount));
        round.AddHand(hand);

        return this;
    }

    public override RoundState WithdrawPlayerBet(GameRound round, Guid playerId)
    {
        round.RemoveHandsForPlayer(playerId);
        return this;
    }

    public override RoundState CloseBetting(GameRound round)
    {
        if (!round.Hands.Any())
            throw new InvalidOperationException("No bets placed.");

        return new DealingState();
    }
}