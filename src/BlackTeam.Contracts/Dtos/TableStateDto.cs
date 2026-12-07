namespace BlackTeam.Contracts.Dtos;

public sealed record CardDto(
    string? Suit,
    string? Rank,
    int BaseValue,
    bool IsHidden);

public sealed record BetDto(
    Guid Id,
    string Type,
    string Status,
    decimal Amount,
    decimal? Payout);

public sealed record HandDto(
    Guid Id,
    Guid PlayerId,
    string PlayerUsername,
    int SeatIndex,
    int HandIndex,
    Guid? ParentHandId,
    string Status,
    int Value,
    bool IsSoft,
    bool IsBlackjack,
    bool IsBusted,
    bool IsDoubled,
    bool CanSplit,
    bool CanDouble,
    bool CanSurrender,
    IReadOnlyList<CardDto> Cards,
    IReadOnlyList<BetDto> Bets);

public sealed record SeatedPlayerDto(
    Guid PlayerId,
    string Username,
    decimal Bankroll,
    int SeatIndex,
    string Status);

public sealed record TableStateDto(
    Guid TableId,
    string TableName,
    decimal MinBet,
    decimal MaxBet,
    bool DealerHitsSoft17,
    bool AllowSurrender,
    Guid? RoundId,
    int RoundNumber,
    string Status,
    Guid? ActiveHandId,
    IReadOnlyList<CardDto> DealerCards,
    int DealerValue,
    bool DealerIsBusted,
    bool DealerIsBlackjack,
    IReadOnlyList<HandDto> Hands,
    int ShoeCardsRemaining,
    int ShoeTotalCards,
    IReadOnlyList<SeatedPlayerDto> SeatedPlayers,
    DateTime? PhaseDeadlineUtc = null,
    DateTime? ServerUtcNow = null);