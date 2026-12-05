using BlackTeam.BLL.Enums;

namespace BlackTeam.BLL.Entities;

public sealed class Shoe
{
    private readonly List<Card> _cards = new();

    public Guid Id { get; private set; }
    public Guid TableId { get; private set; }
    public int DeckCount { get; private set; }
    public int Seed { get; private set; }
    public int CardsDrawn { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public IReadOnlyCollection<Card> Cards => _cards.AsReadOnly();

    public int TotalCards => DeckCount * 52;
    public int CardsRemaining => _cards.Count - CardsDrawn;

    private Shoe() { }

    public Shoe(Guid tableId, int deckCount, int seed)
    {
        if (deckCount <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(deckCount),
                "Deck count must be greater than zero.");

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
        if (CardsDrawn >= _cards.Count)
            throw new InvalidOperationException("Shoe is empty.");

        return _cards[CardsDrawn++];
    }

    public bool NeedsReshuffle(double penetrationPercent)
    {
        if (penetrationPercent < 0 || penetrationPercent > 1)
            throw new ArgumentOutOfRangeException(
                nameof(penetrationPercent),
                "Penetration percent must be between 0 and 1.");

        return (double)CardsDrawn / TotalCards >= penetrationPercent;
    }

    public void RestoreCardsDrawn(int cardsDrawn)
    {
        if (cardsDrawn < 0 || cardsDrawn > _cards.Count)
            throw new ArgumentOutOfRangeException(nameof(cardsDrawn));

        CardsDrawn = cardsDrawn;
    }
}