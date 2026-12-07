using BlackTeam.BLL.Enums;

namespace BlackTeam.BLL.Entities;

public sealed class Bet
{
    public Guid Id { get; private set; }
    public Guid HandId { get; private set; }
    public Guid PlayerId { get; private set; }
    public BetType Type { get; private set; }
    public BetStatus Status { get; private set; }
    public decimal Amount { get; private set; }
    public decimal? Payout { get; private set; }

    private Bet() { }

    public Bet(Guid handId, Guid playerId,
        BetType type, decimal amount)
    {
        if (amount <= 0m)
            throw new ArgumentOutOfRangeException(nameof(amount), "Bet amount must be positive.");

        Id = Guid.NewGuid();
        HandId = handId;
        PlayerId = playerId;
        Type = type;
        Amount = amount;
        Status = BetStatus.Placed;
    }

    private void EnsureNotSettled()
    {
        if (Status != BetStatus.Placed)
            throw new InvalidOperationException("Bet is already settled.");
    }

    public void MarkWon(decimal multiplier)
    {
        EnsureNotSettled();
        if (multiplier <= 1m)
            throw new ArgumentOutOfRangeException(nameof(multiplier), "Win payout multiplier must be greater than 1.");

        Status = BetStatus.Won;
        Payout = Amount * multiplier;
    }

    public void MarkLost()
    {
        EnsureNotSettled();
        Status = BetStatus.Lost;
        Payout = 0m;
    }

    public void MarkPushed()
    {
        EnsureNotSettled();
        Status = BetStatus.Pushed;
        Payout = Amount;
    }

    public void MarkSurrendered()
    {
        EnsureNotSettled();
        Status = BetStatus.Surrendered;
        Payout = Amount / 2m;
    }

    public void MarkRefunded()
    {
        EnsureNotSettled();
        Status = BetStatus.Refunded;
        Payout = Amount;
    }

    public Bet Clone() => new()
    {
        Id = Id,
        HandId = HandId,
        PlayerId = PlayerId,
        Type = Type,
        Status = Status,
        Amount = Amount,
        Payout = Payout,
    };
}