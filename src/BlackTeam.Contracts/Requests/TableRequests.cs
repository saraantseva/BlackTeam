namespace BlackTeam.Contracts.Requests;

public sealed record JoinTableRequest(Guid TableId);

public sealed record PlaceBetRequest(
    Guid TableId,
    Guid RoundId,
    decimal Amount);

public sealed record PlayerActionRequest(
    Guid TableId,
    Guid RoundId,
    Guid HandId);

public sealed record StartRoundRequest(
    Guid TableId);
