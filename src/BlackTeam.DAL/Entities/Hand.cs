using BlackTeam.DAL.Enums;

namespace BlackTeam.DAL.Entities;

public sealed class Hand
{
    public Guid Id { get; private set; }
    public Guid RoundId { get; private set; }
    public Guid PlayerId { get; private set; }
    public int SeatIndex { get; private set; }
    public int HandIndex { get; private set; }
    public Guid? ParentHandId { get; private set; }

    public List<Card> Cards { get; private set; } = new();
    public HandStatus Status { get; private set; } = HandStatus.Active;
    public bool IsDoubled { get; private set; }

    private Hand() { }

    public Hand(Guid roundId, Guid playerId, int seatIndex, int handIndex, Guid? parentHandId = null)
    {
        if (roundId == Guid.Empty)
        {
            throw new ArgumentException("RoundId required.", nameof(roundId));
        }

        if (playerId == Guid.Empty)
        {
            throw new ArgumentException("PlayerId required.", nameof(playerId));
        }

        if (seatIndex < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(seatIndex));
        }

        if (handIndex < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(handIndex));
        }

        Id = Guid.NewGuid();
        RoundId = roundId;
        PlayerId = playerId;
        SeatIndex = seatIndex;
        HandIndex = handIndex;
        ParentHandId = parentHandId;
    }

    public int CardCount => Cards.Count;
}