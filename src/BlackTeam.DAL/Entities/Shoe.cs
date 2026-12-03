using BlackTeam.DAL.Enums;

namespace BlackTeam.DAL.Entities;

public sealed class Shoe
{
    private readonly List<Card> _cards = new();

    public Guid Id { get; private set; }
    public Guid TableId { get; private set; }
    public int DeckCount { get; private set; }
    public int Seed { get; private set; }
    public int CardsDrawn { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public int TotalCards => DeckCount * 52;
    public int CardsRemaining => TotalCards - CardsDrawn;

    private Shoe() { }

    public Shoe(Guid tableId, int deckCount, int seed)
    {
        Id = Guid.NewGuid();
        TableId = tableId;
        DeckCount = deckCount;
        Seed = seed;
        CreatedAt = DateTime.UtcNow;

        InitializeDeck();
        Shuffle(new Random(seed));
    }

    private void InitializeDeck()
    {
        for (int i = 0; i < DeckCount; i++)
        {
            foreach (Suit suit in Enum.GetValues<Suit>())
            {
                foreach (Rank rank in Enum.GetValues<Rank>())
                {
                    _cards.Add(new Card(suit, rank));
                }
            }
        }
    }

    private void Shuffle(Random rng)
    {
        int n = _cards.Count;
        while (n > 1)
        {
            n--;
            int k = rng.Next(n + 1);
            (_cards[k], _cards[n]) = (_cards[n], _cards[k]);
        }
    }

    public Card Draw()
    {
        if (CardsRemaining == 0) throw new InvalidOperationException("Shoe is empty.");
        var card = _cards[0];
        _cards.RemoveAt(0);
        CardsDrawn++;
        return card;
    }

    public bool NeedsReshuffle(double penetrationPercent) => (double)CardsDrawn / TotalCards >= penetrationPercent;
}