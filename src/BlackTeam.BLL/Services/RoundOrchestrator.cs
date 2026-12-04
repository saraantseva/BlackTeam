using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Enums;
using BlackTeam.DAL.Specifications;

namespace BlackTeam.BLL.Services;

public sealed class RoundOrchestrator
{
    private readonly IUnitOfWork _uow;
    private readonly SettlementService _settlement;
    private readonly GameStateMapper _mapper;
    private readonly ICacheService _cache;
    private readonly IRealtimeNotifier _notifier;

    public RoundOrchestrator(
        IUnitOfWork uow,
        SettlementService settlement,
        GameStateMapper mapper,
        ICacheService cache,
        IRealtimeNotifier notifier)
    {
        _uow = uow;
        _settlement = settlement;
        _mapper = mapper;
        _cache = cache;
        _notifier = notifier;
    }

    public async Task CompleteDealerTurnIfNeededAsync(
        GameRound round,
        Shoe shoe,
        CancellationToken ct = default)
    {
        if (round.Status == RoundStatus.DealerTurn)
        {
            round.PlayDealer(shoe.Draw);
            round.Settle();
            await _settlement.PayOutAsync(round, ct);
        }
    }

    public async Task<TableStateDto> CacheAndBroadcastAsync(
        GameTable table,
        GameRound? round,
        Shoe? shoe,
        CancellationToken ct = default)
    {
        var playerIds = round?.Hands.Select(h => h.PlayerId).Distinct().ToList() ?? [];
        var usernames = new Dictionary<Guid, string>();

        if (playerIds.Count > 0)
        {
            var players = await _uow.Players.ListAsync(new PlayersByIdsSpec(playerIds), ct);
            foreach (var p in players)
                usernames[p.Id] = p.Username;
        }

        var dto = _mapper.Map(table, round, shoe, usernames);
        await _cache.SetAsync(TableStateCacheKey(table.Id), dto, TimeSpan.FromMinutes(30), ct);
        await _notifier.BroadcastTableStateAsync(table.Id, dto, ct);

        return dto;
    }

    public static string TableStateCacheKey(Guid tableId) => $"table:state:{tableId}";
}