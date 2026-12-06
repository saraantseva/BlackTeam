using BlackTeam.BLL.Abstractions.Commands;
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

        var session = tableManager.Join(command.TableId, command.PlayerId);
        var shoe = shoeService.GetOrCreateShoe(session, table);

        var state = await orchestrator.BroadcastStateAsync(table, session.CurrentRound, shoe, ct);

        await orchestrator.BroadcastLobbyAsync(ct);

        return state;
    }
}