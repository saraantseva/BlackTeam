namespace BlackTeam.Contracts;

public sealed record JoinTableRequest(
    Guid TableId,
    Guid PlayerId);

public sealed record StartRoundRequest(
    Guid TableId);

public sealed record PlaceBetRequest(
    Guid TableId,
    Guid RoundId,
    Guid PlayerId,
    int SeatIndex,
    decimal Amount);

public sealed record CloseBettingRequest(
    Guid TableId,
    Guid RoundId);

public sealed record PlayerActionRequest(
    Guid TableId,
    Guid RoundId,
    Guid PlayerId,
    Guid HandId);