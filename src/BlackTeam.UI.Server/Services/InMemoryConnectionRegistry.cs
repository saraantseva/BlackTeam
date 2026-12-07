
using System.Collections.Concurrent;

namespace BlackTeam.UI.Server.Services;

public sealed class InMemoryConnectionRegistry : IConnectionRegistry
{
    private readonly ConcurrentDictionary<string, ConnectionInfo> _connections = new();

    public void Register(string connectionId, Guid playerId)
        => _connections.AddOrUpdate(
            connectionId,
            _ => new ConnectionInfo(playerId, null),
            (_, old) => old with { PlayerId = playerId });

    public void SetTable(string connectionId, Guid? tableId)
    {
        while (_connections.TryGetValue(connectionId, out var current))
        {
            var updated = current with { TableId = tableId };
            if (_connections.TryUpdate(connectionId, updated, current))
                return;
        }
    }

    public ConnectionInfo? Get(string connectionId)
        => _connections.TryGetValue(connectionId, out var info) ? info : null;

    public ConnectionInfo? Remove(string connectionId)
        => _connections.TryRemove(connectionId, out var info) ? info : null;

    public bool HasActiveConnectionForTable(Guid playerId, Guid tableId, string? excludingConnectionId = null)
        => _connections.Any(kvp =>
            kvp.Key != excludingConnectionId &&
            kvp.Value.PlayerId == playerId &&
            kvp.Value.TableId == tableId);
}