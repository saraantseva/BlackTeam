namespace BlackTeam.BLL.Abstractions.Messaging;

public interface IRealtimeNotifier
{
    Task BroadcastTableStateAsync(string groupName, object state, CancellationToken ct = default);
    Task BroadcastLobbyAsync(object lobby, CancellationToken ct = default);
    Task SendErrorAsync(string connectionId, string message, CancellationToken ct = default);
}