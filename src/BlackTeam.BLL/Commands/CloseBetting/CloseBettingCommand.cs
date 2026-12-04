using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Cqrs;
using BlackTeam.BLL.Services;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Specifications;

namespace BlackTeam.BLL.Commands.CloseBetting;

public sealed record CloseBettingCommand(Guid TableId, Guid RoundId) : ICommand;

public sealed class CloseBettingCommandHandler : ICommandHandler<CloseBettingCommand>
{
    private readonly IUnitOfWork _uow;
    private readonly RoundLockService _lockService;
    private readonly RoundOrchestrator _orchestrator;

    public CloseBettingCommandHandler(
        IUnitOfWork uow,
        RoundLockService lockService,
        RoundOrchestrator orchestrator)
    {
        _uow = uow;
        _lockService = lockService;
        _orchestrator = orchestrator;
    }

    public async Task HandleAsync(CloseBettingCommand command, CancellationToken ct = default)
    {
        await using var _ = await _lockService.AcquireTableLockAsync(command.TableId, ct);

        GameTable table;
        GameRound round;
        Shoe shoe;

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

            if (round.PlayerCount < 2)
                throw new InvalidOperationException("At least 2 players must place bets.");

            shoe = await _uow.Shoes.GetByIdAsync(round.ShoeId, ct)
                ?? throw new InvalidOperationException("Shoe not found.");

            round.CloseBetting();
            round.DealInitialCards(shoe.Draw);

            await _orchestrator.CompleteDealerTurnIfNeededAsync(round, shoe, ct);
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