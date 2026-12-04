namespace BlackTeam.Contracts.Dtos
{
    public sealed record LobbyTableDto(
        Guid Id,
        string Name,
        string Variant,
        decimal MinBet,
        decimal MaxBet,
        int DeckCount,
        bool DealerHitsSoft17,
        bool AllowSurrender,
        bool AllowDoubleAfterSplit,
        int MaxSplits,
        bool IsActive,
        string? CurrentRoundStatus,
        int PlayersCount);
}
