namespace BlackTeam.UI.Server.Services;

public sealed record ConnectionInfo(Guid PlayerId, Guid? TableId);

public interface IConnectionRegistry
{
    void Register(string connectionId, Guid playerId);
    void SetTable(string connectionId, Guid? tableId);
    ConnectionInfo? Get(string connectionId);
    ConnectionInfo? Remove(string connectionId);
    bool HasActiveConnectionForTable(Guid playerId, Guid tableId, string? excludingConnectionId = null);
}
