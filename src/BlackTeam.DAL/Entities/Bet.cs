using BlackTeam.DAL.Enums;

namespace BlackTeam.DAL.Entities;

public sealed class Bet
{
    public Guid Id { get; private set; }
    public Guid HandId { get; private set; }
    public Guid PlayerId { get; private set; }
    public BetType Type { get; private set; }
    public BetStatus Status { get; private set; }
    public decimal Amount { get; private set; }
    public decimal? Payout { get; private set; }
    public DateTime PlacedAt { get; private set; }
    public DateTime? SettledAt { get; private set; }

    private Bet() { }

    public Bet(Guid handId, Guid playerId, BetType type, decimal amount)
    {
        Id = Guid.NewGuid();
        HandId = handId;
        PlayerId = playerId;
        Type = type;
        Amount = amount;
        Status = BetStatus.Placed;
        PlacedAt = DateTime.UtcNow;
    }

    public void MarkWon(decimal multiplier)
    {
        Status = BetStatus.Won;
        Payout = Amount * multiplier;
        SettledAt = DateTime.UtcNow;
    }

    public void MarkLost()
    {
        Status = BetStatus.Lost;
        Payout = 0m;
        SettledAt = DateTime.UtcNow;
    }

    public void MarkPushed()
    {
        Status = BetStatus.Pushed;
        Payout = Amount;
        SettledAt = DateTime.UtcNow;
    }

    public void MarkSurrendered()
    {
        Status = BetStatus.Surrendered;
        Payout = Amount / 2m;
        SettledAt = DateTime.UtcNow;
    }
}