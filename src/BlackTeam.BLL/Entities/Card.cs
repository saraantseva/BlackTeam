using BlackTeam.DAL.Enums2;

namespace BlackTeam.BLL.Entities;

public sealed class Card
{
    public Suit Suit { get; private set; }
    public Rank Rank { get; private set; }

    private Card() { }

    public Card(Suit suit, Rank rank)
    {
        if (!Enum.IsDefined(suit))
            throw new ArgumentOutOfRangeException(nameof(suit));
        if (!Enum.IsDefined(rank))
            throw new ArgumentOutOfRangeException(nameof(rank));

        Suit = suit;
        Rank = rank;
    }

    public int BaseValue => Rank switch
    {
        Rank.Ace => 11,
        Rank.Jack or Rank.Queen or Rank.King => 10,
        _ => (int)Rank
    };

    public bool IsAce => Rank == Rank.Ace;
    public bool IsFace => Rank is Rank.Jack or Rank.Queen or Rank.King;
}