using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services.Game;
using BlackTeam.BLL.Services.Mapping;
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
    ITableBroadcaster broadcaster) : IRequestHandler<JoinTableCommand, TableStateDto>
{
    public async Task<TableStateDto> Handle(JoinTableCommand command, CancellationToken ct = default)
    {
        var table = (await uow.Tables.GetWithConfigurationAsync(command.TableId, ct))?.ToDomain()
            ?? throw new InvalidOperationException("Table not found.");

        table.EnsureActive();

        var player = await uow.Players.GetReadOnlyByIdAsync(command.PlayerId, ct)
            ?? throw new InvalidOperationException("Player not found.");

        if (!player.IsActive)
            throw new InvalidOperationException("Player is not active.");

        var joinResult = tableManager.JoinWithResult(command.TableId, command.PlayerId);
        try
        {
            var shoe = shoeService.GetOrCreateShoe(joinResult.Session, table);
            var state = await broadcaster.BroadcastStateAsync(table, joinResult.Session.CurrentRound, shoe, ct);
            await broadcaster.BroadcastLobbyAsync(ct);
            return state;
        }
        catch
        {
            tableManager.RollbackJoin(command.TableId, command.PlayerId, joinResult);
            throw;
        }
    }
}