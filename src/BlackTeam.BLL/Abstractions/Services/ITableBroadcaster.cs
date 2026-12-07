using BlackTeam.BLL.Entities;
using BlackTeam.Contracts.Dtos;

namespace BlackTeam.BLL.Abstractions.Services;

public interface ITableBroadcaster
{
    Task<TableStateDto> BroadcastStateAsync(
        TableInfo table,
        GameRound? round,
        Shoe? shoe,
        CancellationToken ct = default);

    Task BroadcastLobbyAsync(CancellationToken ct = default);
}