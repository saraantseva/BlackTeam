namespace BlackTeam.Contracts.TableRequests;

public sealed record PlayerActionRequest(
    Guid TableId,
    Guid RoundId,
    Guid PlayerId,
    Guid HandId);