namespace BlackTeam.Contracts.TableRequests;

public sealed record JoinTableRequest(
    Guid TableId,
    Guid PlayerId);
