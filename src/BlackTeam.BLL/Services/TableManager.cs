using BlackTeam.BLL.Abstractions.Services;

namespace BlackTeam.BLL.Services;

public sealed class TableManager
{
    private readonly ICacheService _cache;

    public TableManager(ICacheService cache)
    {
        _cache = cache;
    }

    private static string PlayersKey(Guid tableId) => $"table:players:{tableId}";

    public async Task<IReadOnlyCollection<Guid>> JoinAsync(Guid tableId, Guid playerId, CancellationToken ct = default)
    {
        var players = await GetPlayersInternalAsync(tableId, ct);
        players.Add(playerId);
        await _cache.SetAsync(PlayersKey(tableId), players, TimeSpan.FromHours(6), ct);
        return players;
    }

    public async Task<IReadOnlyCollection<Guid>> LeaveAsync(Guid tableId, Guid playerId, CancellationToken ct = default)
    {
        var players = await GetPlayersInternalAsync(tableId, ct);
        players.Remove(playerId);
        await _cache.SetAsync(PlayersKey(tableId), players, TimeSpan.FromHours(6), ct);
        return players;
    }

    public async Task<IReadOnlyCollection<Guid>> GetPlayersAsync(Guid tableId, CancellationToken ct = default)
        => await GetPlayersInternalAsync(tableId, ct);

    private async Task<HashSet<Guid>> GetPlayersInternalAsync(Guid tableId, CancellationToken ct)
        => await _cache.GetAsync<HashSet<Guid>>(PlayersKey(tableId), ct) ?? new HashSet<Guid>();
}