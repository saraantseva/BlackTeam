using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services.Game;
using BlackTeam.BLL.Services.Mapping;
using BlackTeam.DAL.Abstractions;
using MediatR;

namespace BlackTeam.BLL.Commands.TableCommands;

public sealed record DisconnectFromTableCommand(
    Guid TableId,
    Guid PlayerId) : IRequest, ITableCommand;

public sealed class DisconnectFromTableCommandHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    TableManager tableManager,
    IClock clock,
    RoundOrchestrator orchestrator) : IRequestHandler<DisconnectFromTableCommand>
{
    public async Task Handle(DisconnectFromTableCommand command, CancellationToken ct = default)
    {
        if (!tableManager.MarkDisconnected(command.TableId, command.PlayerId, clock.UtcNow))
            return;

        var table = (await uow.Tables.GetWithConfigurationAsync(command.TableId, ct))?.ToDomain();
        var session = sessionStore.Get(command.TableId);

        if (table is not null && session is not null)
        {
            await orchestrator.BroadcastStateAsync(table, session.CurrentRound, session.CurrentShoe, ct);
        }
    }
}