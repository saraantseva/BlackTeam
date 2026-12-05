using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services;
using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Specifications;
using MediatR;

namespace BlackTeam.BLL.Queries;

public sealed record GetTableStateQuery(Guid TableId) : IRequest<TableStateDto>;

public sealed class GetTableStateQueryHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    ICacheService cache,
    GameStateMapper mapper,
    TableManager tableManager) : IRequestHandler<GetTableStateQuery, TableStateDto>
{
    public async Task<TableStateDto> Handle(GetTableStateQuery query, CancellationToken ct = default)
    {
        var cacheKey = RoundOrchestrator.TableStateCacheKey(query.TableId);
        var cached = await cache.GetAsync<TableStateDto>(cacheKey, ct);
        if (cached is not null)
            return cached;

        var table = await uow.Tables.FirstOrDefaultAsync(
            new TableWithConfigurationSpec(query.TableId, asNoTracking: true), ct)
            ?? throw new InvalidOperationException("Table not found.");

        var session = sessionStore.Get(query.TableId);
        var seats = tableManager.GetSeats(query.TableId);
        var round = seats.Count == 0 ? null : session?.CurrentRound;
        var shoe = session?.CurrentShoe;

        var handPlayerIds = round?.Hands.Select(h => h.PlayerId) ?? [];
        var allPlayerIds = seats.Select(s => s.PlayerId).Concat(handPlayerIds).Distinct().ToList();

        var playersById = new Dictionary<Guid, Player>();
        if (allPlayerIds.Count > 0)
        {
            var players = await uow.Players.ListAsync(new PlayersByIdsSpec(allPlayerIds), ct);
            foreach (var p in players)
                playersById[p.Id] = p;
        }

        var usernames = playersById.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Username);
        var seatedPlayers = seats
            .OrderBy(s => s.SeatIndex)
            .Select(s =>
            {
                playersById.TryGetValue(s.PlayerId, out var p);
                return new SeatedPlayerDto(
                    s.PlayerId,
                    p?.Username ?? "Player",
                    p?.Bankroll ?? 0m,
                    s.SeatIndex,
                    s.Status.ToString());
            })
            .ToList();

        var dto = mapper.Map(table, round, shoe, usernames, seatedPlayers);
        await cache.SetAsync(cacheKey, dto, TimeSpan.FromMinutes(30), ct);
        return dto;
    }
}
