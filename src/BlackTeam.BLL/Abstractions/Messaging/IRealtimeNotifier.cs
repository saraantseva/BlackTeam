using BlackTeam.Contracts;
using BlackTeam.Contracts.Dtos;

namespace BlackTeam.BLL.Abstractions.Messaging;

public interface IRealtimeNotifier
{
    Task BroadcastTableStateAsync(Guid tableId, TableStateDto state, CancellationToken ct = default);
    Task BroadcastLobbyAsync(IReadOnlyList<LobbyTableDto> lobby, CancellationToken ct = default);
    Task SendErrorAsync(string connectionId, string message, CancellationToken ct = default);
}