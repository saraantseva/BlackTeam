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
        if (handId == Guid.Empty) throw new ArgumentException("HandId required.", nameof(handId));
        if (playerId == Guid.Empty) throw new ArgumentException("PlayerId required.", nameof(playerId));
        if (!Enum.IsDefined(type)) throw new ArgumentOutOfRangeException(nameof(type));
        if (amount <= 0) throw new ArgumentOutOfRangeException(nameof(amount), "Bet amount must be positive.");

        Id = Guid.NewGuid();
        HandId = handId;
        PlayerId = playerId;
        Type = type;
        Amount = amount;
        Status = BetStatus.Placed;
        PlacedAt = DateTime.UtcNow;
    }
}