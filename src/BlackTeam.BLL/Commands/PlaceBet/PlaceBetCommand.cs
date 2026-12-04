using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Cqrs;
using BlackTeam.BLL.Services;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Specifications;

namespace BlackTeam.BLL.Commands.PlaceBet;

public sealed record PlaceBetCommand(
    Guid TableId,
    Guid RoundId,
    Guid PlayerId,
    int SeatIndex,
    decimal Amount) : ICommand;

public sealed class PlaceBetCommandHandler : ICommandHandler<PlaceBetCommand>
{
    private readonly IUnitOfWork _uow;
    private readonly RoundLockService _lockService;
    private readonly RoundOrchestrator _orchestrator;

    public PlaceBetCommandHandler(
        IUnitOfWork uow,
        RoundLockService lockService,
        RoundOrchestrator orchestrator)
    {
        _uow = uow;
        _lockService = lockService;
        _orchestrator = orchestrator;
    }

    public async Task HandleAsync(PlaceBetCommand command, CancellationToken ct = default)
    {
        await using var _ = await _lockService.AcquireTableLockAsync(command.TableId, ct);

        GameTable table;
        GameRound round;
        Shoe? shoe;

        await _uow.BeginTransactionAsync(ct);
        try
        {
            table = await _uow.Tables.FirstOrDefaultAsync(new TableWithConfigurationSpec(command.TableId), ct)
                ?? throw new InvalidOperationException("Table not found.");

            round = await _uow.Rounds.FirstOrDefaultAsync(
                new GameRoundWithHandsAndBetsSpec(command.RoundId), ct)
                ?? throw new InvalidOperationException("Round not found.");

            if (round.TableId != command.TableId)
                throw new InvalidOperationException("Round does not belong to this table.");

            var player = await _uow.Players.GetByIdAsync(command.PlayerId, ct)
                ?? throw new InvalidOperationException("Player not found.");

            player.DeductBet(command.Amount);
            round.PlaceBet(command.PlayerId, command.SeatIndex, command.Amount);

            shoe = await _uow.Shoes.GetByIdAsync(round.ShoeId, ct);
            await _uow.CommitAsync(ct);
        }
        catch
        {
            await _uow.RollbackAsync(ct);
            throw;
        }

        await _orchestrator.CacheAndBroadcastAsync(table, round, shoe, ct);
    }
}