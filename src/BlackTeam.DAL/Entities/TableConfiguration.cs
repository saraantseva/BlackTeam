using BlackTeam.DAL.Enums;

namespace BlackTeam.DAL.Entities;

public sealed class TableConfiguration
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public GameVariant Variant { get; private set; }
    public int DeckCount { get; private set; }
    public decimal MinBet { get; private set; }
    public decimal MaxBet { get; private set; }
    public decimal BlackjackPayout { get; private set; }
    public decimal InsurancePayout { get; private set; }
    public bool DealerHitsSoft17 { get; private set; }
    public bool AllowSurrender { get; private set; }
    public bool AllowDoubleAfterSplit { get; private set; }
    public int MaxSplits { get; private set; }

    private TableConfiguration() { }

    public TableConfiguration(
        string name,
        GameVariant variant,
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
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Config name required.", nameof(name));
        if (!Enum.IsDefined(variant))
            throw new ArgumentOutOfRangeException(nameof(variant));
        if (deckCount <= 0)
            throw new ArgumentOutOfRangeException(nameof(deckCount));
        if (minBet <= 0 || maxBet <= 0 || minBet > maxBet)
            throw new ArgumentOutOfRangeException(nameof(minBet), "Invalid bet limits.");
        if (blackjackPayout <= 0 || insurancePayout <= 0)
            throw new ArgumentOutOfRangeException(nameof(blackjackPayout), "Payout must be positive.");
        if (maxSplits < 0)
            throw new ArgumentOutOfRangeException(nameof(maxSplits));

        Id = Guid.NewGuid();
        Name = name.Trim();
        Variant = variant;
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
}