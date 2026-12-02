using BlackTeam.DAL.Enums;

namespace BlackTeam.DAL.Entities;

public sealed class GameRound
{
    public Guid Id { get; private set; }
    public Guid TableId { get; private set; }
    public Guid ShoeId { get; private set; }
    public int RoundNumber { get; private set; }
    public RoundStatus Status { get; private set; }

    public List<Card> DealerCards { get; private set; } = new();
    public bool DealerIsBlackjack { get; private set; }
    public bool DealerIsBusted { get; private set; }

    public DateTime StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    private GameRound() { }

    public GameRound(Guid tableId, Guid shoeId, int roundNumber)
    {
        if (tableId == Guid.Empty) throw new ArgumentException("TableId required.", nameof(tableId));
        if (shoeId == Guid.Empty) throw new ArgumentException("ShoeId required.", nameof(shoeId));
        if (roundNumber <= 0) throw new ArgumentOutOfRangeException(nameof(roundNumber));

        Id = Guid.NewGuid();
        TableId = tableId;
        ShoeId = shoeId;
        RoundNumber = roundNumber;
        Status = RoundStatus.Waiting;
        StartedAt = DateTime.UtcNow;
    }

    public int DealerCardCount => DealerCards.Count;
}