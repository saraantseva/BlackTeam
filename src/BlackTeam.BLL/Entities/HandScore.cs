using BlackTeam.Contracts;

namespace BlackTeam.BLL.Entities;

public readonly record struct HandScore
{
    private readonly int _cardsCount;

    public int Value { get; }
    public bool IsSoft { get; }
    public bool IsBusted => Value > 21;
    public bool IsBlackjack => _cardsCount == 2 && Value == 21;

    public HandScore(IReadOnlyCollection<Card> cards)
    {
        var result = BlackjackScoreCalculator.Calculate(cards, c => c.BaseValue, c => c.IsAce);
        Value = result.Value;
        IsSoft = result.IsSoft;
        _cardsCount = result.CardCount;
    }
}