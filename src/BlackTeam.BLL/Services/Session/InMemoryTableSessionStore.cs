using BlackTeam.BLL.Abstractions.Services;
using System.Collections.Concurrent;

namespace BlackTeam.BLL.Services.Session;

public sealed class InMemoryTableSessionStore : ITableSessionStore
{
    private readonly ConcurrentDictionary<Guid, TableSession> _sessions = new();

    public TableSession GetOrCreate(Guid tableId)
        => _sessions.GetOrAdd(tableId, id => new TableSession(id));

    public TableSession? Get(Guid tableId)
        => _sessions.TryGetValue(tableId, out var session) ? session : null;

    public void Remove(Guid tableId)
        => _sessions.TryRemove(tableId, out _);

    public IReadOnlyList<Guid> GetActiveTableIds()
        => _sessions.Keys.ToList();
}