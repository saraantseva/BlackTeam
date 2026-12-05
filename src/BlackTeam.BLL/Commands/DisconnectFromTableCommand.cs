using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services;
using BlackTeam.DAL.Specifications;
using MediatR;

namespace BlackTeam.BLL.Commands.DisconnectFromTable;

public sealed record DisconnectFromTableCommand(Guid TableId, Guid PlayerId) : IRequest;

public sealed class DisconnectFromTableCommandHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    IClock clock,
    RoundLockService lockService,
    TableManager tableManager,
    RoundOrchestrator orchestrator) : IRequestHandler<DisconnectFromTableCommand>
{
    public async Task Handle(DisconnectFromTableCommand command, CancellationToken ct = default)
    {
        await using var _ = await lockService.AcquireTableLockAsync(command.TableId, ct);

        if (!tableManager.MarkDisconnected(command.TableId, command.PlayerId, clock.UtcNow))
            return;

        var table = await uow.Tables.FirstOrDefaultAsync(
            new TableWithConfigurationSpec(command.TableId, asNoTracking: true), ct);
        var session = sessionStore.Get(command.TableId);

        if (table is not null && session is not null)
        {
            await orchestrator.CacheAndBroadcastAsync(table, session.CurrentRound, session.CurrentShoe, ct);
        }
    }
}
