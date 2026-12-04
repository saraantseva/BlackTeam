using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Cqrs;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services;
using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Specifications;

namespace BlackTeam.BLL.Queries.GetTableState;

public sealed record GetTableStateQuery(Guid TableId) : IQuery<TableStateDto>;

public sealed class GetTableStateQueryHandler(
    IUnitOfWork uow,
    ICacheService cache,
    GameStateMapper mapper) : IQueryHandler<GetTableStateQuery, TableStateDto>
{
    public async Task<TableStateDto> HandleAsync(GetTableStateQuery query, CancellationToken ct = default)
    {
        var cacheKey = RoundOrchestrator.TableStateCacheKey(query.TableId);
        var cached = await cache.GetAsync<TableStateDto>(cacheKey, ct);
        if (cached is not null)
            return cached;

        var table = await uow.Tables.FirstOrDefaultAsync(
            new TableWithConfigurationSpec(query.TableId, asNoTracking: true), ct)
            ?? throw new InvalidOperationException("Table not found.");

        var round = await uow.Rounds.FirstOrDefaultAsync(
            new LatestRoundByTableSpec(query.TableId, asNoTracking: true), ct);

        var shoe = await uow.Shoes.FirstOrDefaultAsync(
            new LatestShoeByTableSpec(query.TableId, asNoTracking: true), ct);

        var playerIds = round?.Hands.Select(h => h.PlayerId).Distinct().ToList() ?? [];
        var usernames = new Dictionary<Guid, string>();

        if (playerIds.Count > 0)
        {
            var players = await uow.Players.ListAsync(new PlayersByIdsSpec(playerIds), ct);
            foreach (var p in players)
                usernames[p.Id] = p.Username;
        }

        var dto = mapper.Map(table, round, shoe, usernames);
        await cache.SetAsync(cacheKey, dto, TimeSpan.FromMinutes(30), ct);
        return dto;
    }
}