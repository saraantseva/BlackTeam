namespace BlackTeam.Contracts.TableRequests;

public sealed record PlaceBetRequest(
    Guid TableId,
    Guid RoundId,
    Guid PlayerId,
    int SeatIndex,
    decimal Amount);
