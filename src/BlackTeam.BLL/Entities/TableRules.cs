namespace BlackTeam.BLL.Entities;

public sealed record TableRules
{
    public Guid Id { get; }
    public string Name { get; }
    public int DeckCount { get; }
    public decimal MinBet { get; }
    public decimal MaxBet { get; }
    public decimal BlackjackPayout { get; }
    public decimal InsurancePayout { get; }
    public bool DealerHitsSoft17 { get; }
    public bool AllowSurrender { get; }
    public bool AllowDoubleAfterSplit { get; }
    public int MaxSplits { get; }

    public TableRules(
        Guid id,
        string name,
        int deckCount,
        decimal minBet,
        decimal maxBet,
        decimal blackjackPayout,
        decimal insurancePayout,
        bool dealerHitsSoft17,
        bool allowSurrender,
        bool allowDoubleAfterSplit,
        int maxSplits)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Configuration id is required.", nameof(id));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Config name required.", nameof(name));
        if (deckCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(deckCount), "Deck count must be positive.");
        if (minBet <= 0m || maxBet <= 0m || minBet > maxBet)
            throw new ArgumentOutOfRangeException(nameof(minBet), "Invalid bet limits.");
        if (blackjackPayout <= 0m || insurancePayout <= 0m)
            throw new ArgumentOutOfRangeException(nameof(blackjackPayout), "Payout must be positive.");
        if (maxSplits < 0)
            throw new ArgumentOutOfRangeException(nameof(maxSplits), "Max splits cannot be negative.");

        Id = id;
        Name = name.Trim();
        DeckCount = deckCount;
        MinBet = minBet;
        MaxBet = maxBet;
        BlackjackPayout = blackjackPayout;
        InsurancePayout = insurancePayout;
        DealerHitsSoft17 = dealerHitsSoft17;
        AllowSurrender = allowSurrender;
        AllowDoubleAfterSplit = allowDoubleAfterSplit;
        MaxSplits = maxSplits;
    }

    public decimal BlackjackTotalMultiplier => 1m + BlackjackPayout;
    public decimal InsuranceTotalMultiplier => 1m + InsurancePayout;

    public bool IsBetWithinLimits(decimal amount) => amount >= MinBet && amount <= MaxBet;
    public bool CanResplit(int currentSplits) => currentSplits < MaxSplits;
}