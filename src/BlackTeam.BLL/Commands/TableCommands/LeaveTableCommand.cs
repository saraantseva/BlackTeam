using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Queries;
using BlackTeam.BLL.Services.Game;
using BlackTeam.DAL.Abstractions;
using MediatR;

namespace BlackTeam.BLL.Commands.TableCommands;

public sealed record LeaveTableCommand(
    Guid TableId, 
    Guid PlayerId) : IRequest, ITableCommand;

public sealed class LeaveTableCommandHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    TableLifecycleService lifecycleService,
    RoundOrchestrator orchestrator,
    IRealtimeNotifier notifier,
    ISender sender) : IRequestHandler<LeaveTableCommand>
{
    public async Task Handle(LeaveTableCommand command, CancellationToken ct = default)
    {
        var session = sessionStore.Get(command.TableId);
        if (session is null)
            return;

        var table = await uow.Tables.GetWithConfigurationAsync(command.TableId, ct);
        var result = await lifecycleService.RemovePlayerAsync(table, session, command.PlayerId, ct);
        if (!result.Removed)
            return;

        if (table is not null)
            await orchestrator.BroadcastStateAsync(table, result.Round, result.Shoe, ct);

        var lobby = await sender.Send(new GetLobbyQuery(), ct);
        await notifier.BroadcastLobbyAsync(lobby, ct);
    }
}
