using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Services.Game;
using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Entities;

namespace BlackTeam.BLL.Services.Mapping;

public sealed class TableStateBuilder(
    IUnitOfWork uow,
    TableManager tableManager,
    GameStateMapper mapper) : ITableStateBuilder
{
    public async Task<TableStateDto> BuildAsync(
        GameTable table,
        GameRound? round,
        Shoe? shoe,
        CancellationToken ct = default)
    {
        var seats = tableManager.GetSeats(table.Id);
        var effectiveRound = seats.Count == 0 ? null : round;

        var handPlayerIds = effectiveRound?.Hands.Select(h => h.PlayerId) ?? [];
        var allPlayerIds = seats
            .Select(s => s.PlayerId)
            .Concat(handPlayerIds)
            .Distinct()
            .ToList();

        var players = await uow.Players.GetByIdsAsync(allPlayerIds, asNoTracking: true, ct);
        var playersById = players.ToDictionary(p => p.Id);

        var usernames = playersById.ToDictionary(kvp => kvp.Key, kvp => kvp.Value.Username);
        var seatedPlayers = seats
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

        return mapper.Map(table, effectiveRound, shoe, usernames, seatedPlayers);
    }
}
