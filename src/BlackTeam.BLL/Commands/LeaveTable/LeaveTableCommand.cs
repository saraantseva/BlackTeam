using BlackTeam.BLL.Abstractions.Cqrs;
using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.BLL.Queries.GetLobby;
using BlackTeam.BLL.Services;

namespace BlackTeam.BLL.Commands.LeaveTable;

public sealed record LeaveTableCommand(Guid TableId, Guid PlayerId) : ICommand;

public sealed class LeaveTableCommandHandler : ICommandHandler<LeaveTableCommand>
{
    private readonly TableManager _tableManager;
    private readonly IRealtimeNotifier _notifier;
    private readonly GetLobbyQueryHandler _lobbyQuery;

    public LeaveTableCommandHandler(
        TableManager tableManager,
        IRealtimeNotifier notifier,
        GetLobbyQueryHandler lobbyQuery)
    {
        _tableManager = tableManager;
        _notifier = notifier;
        _lobbyQuery = lobbyQuery;
    }

    public async Task HandleAsync(LeaveTableCommand command, CancellationToken ct = default)
    {
        await _tableManager.LeaveAsync(command.TableId, command.PlayerId, ct);

        var lobby = await _lobbyQuery.HandleAsync(new GetLobbyQuery(), ct);
        await _notifier.BroadcastLobbyAsync(lobby, ct);
    }
}