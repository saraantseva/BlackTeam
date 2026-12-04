using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Cqrs;
using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.BLL.Queries.GetLobby;
using BlackTeam.BLL.Services;
using BlackTeam.DAL.Specifications;

namespace BlackTeam.BLL.Commands.JoinTable;

public sealed record JoinTableCommand(Guid TableId, Guid PlayerId) : ICommand;

public sealed class JoinTableCommandHandler : ICommandHandler<JoinTableCommand>
{
    private readonly IUnitOfWork _uow;
    private readonly TableManager _tableManager;
    private readonly IRealtimeNotifier _notifier;
    private readonly GetLobbyQueryHandler _lobbyQuery;

    public JoinTableCommandHandler(
        IUnitOfWork uow,
        TableManager tableManager,
        IRealtimeNotifier notifier,
        GetLobbyQueryHandler lobbyQuery)
    {
        _uow = uow;
        _tableManager = tableManager;
        _notifier = notifier;
        _lobbyQuery = lobbyQuery;
    }

    public async Task HandleAsync(JoinTableCommand command, CancellationToken ct = default)
    {
        var table = await _uow.Tables.FirstOrDefaultAsync(
            new TableWithConfigurationSpec(command.TableId, asNoTracking: true), ct)
            ?? throw new InvalidOperationException("Table not found.");

        if (!table.IsActive)
            throw new InvalidOperationException("Table is not active.");

        var player = await _uow.Players.GetByIdAsync(command.PlayerId, ct)
            ?? throw new InvalidOperationException("Player not found.");

        if (!player.IsActive)
            throw new InvalidOperationException("Player is not active.");

        await _tableManager.JoinAsync(command.TableId, command.PlayerId, ct);

        var lobby = await _lobbyQuery.HandleAsync(new GetLobbyQuery(), ct);
        await _notifier.BroadcastLobbyAsync(lobby, ct);
    }
}