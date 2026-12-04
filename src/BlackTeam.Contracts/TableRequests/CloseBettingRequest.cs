namespace BlackTeam.Contracts.TableRequests;

public sealed record CloseBettingRequest(
    Guid TableId,
    Guid RoundId);
