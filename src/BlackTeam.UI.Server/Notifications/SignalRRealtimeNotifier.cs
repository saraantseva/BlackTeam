using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.Contracts;
using BlackTeam.Contracts.Dtos;
using BlackTeam.UI.Server.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace BlackTeam.UI.Server.Notifications;

public sealed class SignalRRealtimeNotifier(
    IHubContext<GameHub, IGameClient> hubContext) : IRealtimeNotifier
{
    public Task BroadcastTableStateAsync(Guid tableId, TableStateDto state, CancellationToken ct = default)
        => hubContext.Clients.Group(HubMethods.TableGroup(tableId)).TableStateUpdated(state);

    public Task BroadcastLobbyAsync(IReadOnlyList<LobbyTableDto> lobby, CancellationToken ct = default)
        => hubContext.Clients.All.LobbyUpdated(lobby);

    public Task SendErrorAsync(string connectionId, string message, CancellationToken ct = default)
        => hubContext.Clients.Client(connectionId).Error(message);
}