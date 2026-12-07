using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;

namespace BlackTeam.BLL.States;

public sealed class PlayerTurnState : RoundState
{
    public override RoundState ForfeitPlayerHands(GameRound round, Guid playerId)
    {
        var activeHands = round.Hands
            .Where(h => h.PlayerId == playerId && h.Status == HandStatus.Active)
            .ToList();

        if (activeHands.Count == 0)
            return this;

        var currentActiveId = round.ActiveHandId;

        foreach (var hand in activeHands)
        {
            if (hand.Id != currentActiveId)
                hand.MarkStood();
        }

        if (currentActiveId.HasValue && activeHands.Any(h => h.Id == currentActiveId.Value))
        {
            round.ActiveHand!.MarkStood();
            return Advance(round);
        }

        return this;
    }

    public override RoundStatus Status => RoundStatus.PlayerTurn;

    public override RoundState Hit(GameRound round, Func<Card> draw)
    {
        var hand = round.ActiveHand
            ?? throw new InvalidOperationException("No active hand.");

        hand.AddCard(draw());

        if (hand.IsBusted) { hand.MarkBusted(); return Advance(round); }
        if (hand.Value == 21) { hand.MarkStood(); return Advance(round); }

        return this;
    }

    public override RoundState Stand(GameRound round)
    {
        var hand = round.ActiveHand
            ?? throw new InvalidOperationException("No active hand.");

        hand.MarkStood();
        return Advance(round);
    }

    public override RoundState Split(GameRound round, Func<Card> draw)
    {
        var hand = round.ActiveHand
            ?? throw new InvalidOperationException("No active hand.");

        round.EnsureCanSplit(hand);

        var splitHand = hand.Split(round.NextHandIndexFor(hand.PlayerId));
        round.AddHand(splitHand);

        hand.AddCard(draw());
        splitHand.AddCard(draw());

        if (splitHand.Value == 21)
        {
            splitHand.MarkStood();
        }

        if (hand.Value == 21)
        {
            hand.MarkStood();
            return Advance(round);
        }

        return this;
    }

    public override RoundState Double(GameRound round, Func<Card> draw)
    {
        var hand = round.ActiveHand
            ?? throw new InvalidOperationException("No active hand.");

        round.EnsureCanDouble(hand);

        hand.DoubleMainBet();
        hand.AddCard(draw());

        if (hand.Value > 21)
        {
            hand.MarkBusted();
        }
        else
        {
            hand.MarkStood();
        }

        return Advance(round);
    }

    public override RoundState Surrender(GameRound round)
    {
        var hand = round.ActiveHand
            ?? throw new InvalidOperationException("No active hand.");

        round.EnsureCanSurrender(hand);

        hand.MarkSurrendered();
        return Advance(round);
    }

    private RoundState Advance(GameRound round)
        => round.TryActivateNextHand() ? this : new DealerTurnState();
}