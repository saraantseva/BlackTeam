using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Queries;
using BlackTeam.BLL.Services;
using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Specifications;
using MediatR;

namespace BlackTeam.BLL.Commands;

public sealed record JoinTableCommand(Guid TableId, Guid PlayerId) : IRequest<TableStateDto>;

public sealed class JoinTableCommandHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    RoundLockService lockService,
    TableManager tableManager,
    ShoeService shoeService,
    RoundOrchestrator orchestrator,
    IRealtimeNotifier notifier,
    ISender sender) : IRequestHandler<JoinTableCommand, TableStateDto>
{
    public async Task<TableStateDto> Handle(JoinTableCommand command, CancellationToken ct = default)
    {
        await using var _ = await lockService.AcquireTableLockAsync(command.TableId, ct);

        var table = await uow.Tables.FirstOrDefaultAsync(
            new TableWithConfigurationSpec(command.TableId, asNoTracking: true), ct)
            ?? throw new InvalidOperationException("Table not found.");

        if (!table.IsActive)
            throw new InvalidOperationException("Table is not active.");

        var player = await uow.Players.GetByIdAsync(command.PlayerId, ct)
            ?? throw new InvalidOperationException("Player not found.");

        if (!player.IsActive)
            throw new InvalidOperationException("Player is not active.");

        tableManager.Join(command.TableId, command.PlayerId);
        var session = sessionStore.GetOrCreate(command.TableId);
        var shoe = shoeService.GetOrCreateShoe(session, table);

        var state = await orchestrator.CacheAndBroadcastAsync(table, session.CurrentRound, shoe, ct);
        var lobby = await sender.Send(new GetLobbyQuery(), ct);
        await notifier.BroadcastLobbyAsync(lobby, ct);

        return state;
    }
}
