using BlackTeam.BLL.Abstractions.Messaging;
using System.Collections.Concurrent;

namespace BlackTeam.BLL.Services
{
    public sealed class InMemoryConnectionRegistry : IConnectionRegistry
    {
        private readonly ConcurrentDictionary<string, ConnectionInfo> _connections = new();

        public void Register(string connectionId, Guid playerId)
            => _connections[connectionId] = new ConnectionInfo(playerId, null);

        public void SetTable(string connectionId, Guid? tableId)
            => _connections.AddOrUpdate(
                connectionId,
                _ => new ConnectionInfo(Guid.Empty, tableId),
                (_, old) => old with { TableId = tableId });

        public ConnectionInfo? Get(string connectionId)
            => _connections.TryGetValue(connectionId, out var info) ? info : null;

        public ConnectionInfo? Remove(string connectionId)
            => _connections.TryRemove(connectionId, out var info) ? info : null;
    }
}