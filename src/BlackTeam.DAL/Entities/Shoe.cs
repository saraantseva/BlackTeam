namespace BlackTeam.DAL.Entities;

public sealed class Shoe
{
    public Guid Id { get; private set; }
    public Guid TableId { get; private set; }
    public int DeckCount { get; private set; }
    public int Seed { get; private set; }
    public int CardsDrawn { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Shoe() { }

    public Shoe(Guid tableId, int deckCount, int seed)
    {
        if (tableId == Guid.Empty) throw new ArgumentException("TableId required.", nameof(tableId));
        if (deckCount <= 0) throw new ArgumentOutOfRangeException(nameof(deckCount));

        Id = Guid.NewGuid();
        TableId = tableId;
        DeckCount = deckCount;
        Seed = seed;
        CardsDrawn = 0;
        CreatedAt = DateTime.UtcNow;
    }

    public int TotalCards => DeckCount * 52;
    public int CardsRemaining => TotalCards - CardsDrawn;
}