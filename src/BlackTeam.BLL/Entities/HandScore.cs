namespace BlackTeam.BLL.Entities;

public readonly record struct HandScore
{
    private readonly int _cardsCount;

    public int Value { get; init; }

    public bool IsSoft { get; init; }
    public bool IsBusted => Value > 21;
    public bool IsBlackjack => _cardsCount == 2 && Value == 21;


    public HandScore(IReadOnlyCollection<Card> cards)
    {
        var sum = 0;
        var aces = 0;
        _cardsCount = cards.Count;

        foreach (var card in cards)
        {
            sum += card.BaseValue;
            if (card.IsAce)
                aces++;
        }

        while (sum > 21 && aces > 0)
        {
            sum -= 10;
            aces--;
        }

        Value = sum;
        IsSoft =  aces > 0 && sum <= 21;
    }

}
