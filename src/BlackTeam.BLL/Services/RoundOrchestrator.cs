using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Entities2;
using BlackTeam.DAL.Enums2;
using BlackTeam.DAL.Specifications;

namespace BlackTeam.BLL.Services;

public sealed class RoundOrchestrator(
    IUnitOfWork uow,
    SettlementService settlement,
    GameStateMapper mapper,
    TableManager tableManager,
    ICacheService cache,
    IRealtimeNotifier notifier)
{
    public async Task CompleteDealerTurnIfNeededAsync(
        TableSession session,
        GameRound round,
        Shoe shoe,
        CancellationToken ct = default)
    {
        if (round.Status == RoundStatus.DealerTurn)
        {
            round.PlayDealer(shoe.Draw);
            round.Settle();
            await settlement.PayOutAsync(round, ct);

            session.CompletedRounds.Insert(0, round);
            if (session.CompletedRounds.Count > 20)
                session.CompletedRounds.RemoveAt(session.CompletedRounds.Count - 1);
        }
    }

    public async Task<TableStateDto> CacheAndBroadcastAsync(
        GameTable table,
        GameRound? round,
        Shoe? shoe,
        CancellationToken ct = default)
    {
        var seats = tableManager.GetSeats(table.Id);
        var seatIds = seats.Select(s => s.PlayerId).ToHashSet();
        var handPlayerIds = round?.Hands.Select(h => h.PlayerId) ?? [];
        var allPlayerIds = seatIds.Concat(handPlayerIds).Distinct().ToList();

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
        await cache.SetAsync(TableStateCacheKey(table.Id), dto, TimeSpan.FromMinutes(30), ct);
        await notifier.BroadcastTableStateAsync(table.Id, dto, ct);

        return dto;
    }

    public static string TableStateCacheKey(Guid tableId) => $"table:state:{tableId}";
}
