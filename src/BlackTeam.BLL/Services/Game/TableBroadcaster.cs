using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Entities;
using BlackTeam.Contracts.Dtos;

namespace BlackTeam.BLL.Services.Game;

internal sealed class TableBroadcaster(
    ITableStateBuilder stateBuilder,
    ILobbyBuilder lobbyBuilder,
    IRealtimeNotifier notifier) : ITableBroadcaster
{
    public async Task<TableStateDto> BroadcastStateAsync(
        TableInfo table,
        GameRound? round,
        Shoe? shoe,
        CancellationToken ct = default)
    {
        var dto = await stateBuilder.BuildAsync(table, round, shoe, ct);
        await notifier.BroadcastTableStateAsync(table.Id, dto, ct);
        return dto;
    }

    public async Task BroadcastLobbyAsync(CancellationToken ct = default)
    {
        var lobby = await lobbyBuilder.BuildAsync(ct);
        await notifier.BroadcastLobbyAsync(lobby, ct);
    }
}