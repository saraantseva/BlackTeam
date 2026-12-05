using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services.Game;
using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Abstractions;
using MediatR;

namespace BlackTeam.BLL.Commands.TableCommands;

public sealed record JoinTableCommand(
    Guid TableId, 
    Guid PlayerId) : IRequest<TableStateDto>, ITableCommand;

public sealed class JoinTableCommandHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    TableManager tableManager,
    ShoeService shoeService,
    RoundOrchestrator orchestrator) : IRequestHandler<JoinTableCommand, TableStateDto>
{
    public async Task<TableStateDto> Handle(JoinTableCommand command, CancellationToken ct = default)
    {
        var table = await uow.Tables.GetWithConfigurationAsync(command.TableId, ct)
            ?? throw new InvalidOperationException("Table not found.");

        if (!table.IsActive)
            throw new InvalidOperationException("Table is not active.");

        var player = await uow.Players.GetByIdAsync(command.PlayerId, asNoTracking: true, ct)
            ?? throw new InvalidOperationException("Player not found.");

        if (!player.IsActive)
            throw new InvalidOperationException("Player is not active.");

        tableManager.Join(command.TableId, command.PlayerId);
        var session = sessionStore.GetOrCreate(command.TableId);
        var shoe = shoeService.GetOrCreateShoe(session, table);

        return await orchestrator.BroadcastStateAsync(table, session.CurrentRound, shoe, ct);
    }
}
