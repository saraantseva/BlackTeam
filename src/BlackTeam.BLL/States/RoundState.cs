using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;

namespace BlackTeam.BLL.States;

public abstract class RoundState
{
    public virtual RoundState ForfeitPlayerHands(GameRound round, Guid playerId) => this;
    public abstract RoundStatus Status { get; }

    public virtual RoundState Cancel(GameRound round)
        => throw NotAllowed(nameof(Cancel));

    public virtual RoundState Start(GameRound round)
        => throw NotAllowed(nameof(Start));

    public virtual RoundState PlaceBet(GameRound round, Guid playerId, int seatIndex, decimal amount)
        => throw NotAllowed(nameof(PlaceBet));

    public virtual RoundState WithdrawPlayerBet(GameRound round, Guid playerId)
        => throw NotAllowed(nameof(WithdrawPlayerBet));

    public virtual RoundState CloseBetting(GameRound round)
        => throw NotAllowed(nameof(CloseBetting));

    public virtual RoundState DealInitialCards(GameRound round, Func<Card> draw)
        => throw NotAllowed(nameof(DealInitialCards));

    public virtual RoundState Hit(GameRound round, Func<Card> draw)
        => throw NotAllowed(nameof(Hit));

    public virtual RoundState Stand(GameRound round)
        => throw NotAllowed(nameof(Stand));

    public virtual RoundState Split(GameRound round, Func<Card> draw)
        => throw NotAllowed(nameof(Split));

    public virtual RoundState Double(GameRound round, Func<Card> draw)
        => throw NotAllowed(nameof(Double));

    public virtual RoundState Surrender(GameRound round)
        => throw NotAllowed(nameof(Surrender));

    public virtual RoundState PlayDealer(GameRound round, Func<Card> draw)
        => throw NotAllowed(nameof(PlayDealer));

    public virtual RoundState Settle(GameRound round)
        => throw NotAllowed(nameof(Settle));

    protected InvalidOperationException NotAllowed(string action)
        => new($"Action '{action}' is not allowed in state '{Status}'.");
}