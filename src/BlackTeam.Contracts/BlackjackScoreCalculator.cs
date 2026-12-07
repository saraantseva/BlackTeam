using BlackTeam.Contracts.Dtos;

namespace BlackTeam.Contracts;

public readonly record struct BlackjackScoreResult(int Value, bool IsSoft, int CardCount)
{
    public bool IsBusted => Value > 21;
    public bool IsBlackjack => CardCount == 2 && Value == 21;
}

public static class BlackjackScoreCalculator
{
    public static BlackjackScoreResult Calculate<T>(
        IEnumerable<T> cards,
        Func<T, int> getBaseValue,
        Func<T, bool> isAce)
    {
        var sum = 0;
        var aces = 0;
        var count = 0;

        foreach (var card in cards)
        {
            sum += getBaseValue(card);
            if (isAce(card))
                aces++;
            count++;
        }

        while (sum > 21 && aces > 0)
        {
            sum -= 10;
            aces--;
        }

        return new BlackjackScoreResult(sum, aces > 0 && sum <= 21, count);
    }

    public static BlackjackScoreResult Calculate(IEnumerable<CardDto> cards)
        => Calculate(
            cards.Where(c => !c.IsHidden),
            c => c.BaseValue,
            c => c.Rank == "Ace");
}