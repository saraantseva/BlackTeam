using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Cqrs;
using BlackTeam.BLL.Services;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Enums;
using BlackTeam.DAL.Specifications;

namespace BlackTeam.BLL.Commands.CancelRound;

public sealed record CancelRoundCommand(Guid TableId, Guid RoundId) : ICommand;

public sealed class CancelRoundCommandHandler(
    IUnitOfWork uow,
    RoundLockService lockService,
    RoundOrchestrator orchestrator) : ICommandHandler<CancelRoundCommand>
{
    public async Task HandleAsync(CancelRoundCommand command, CancellationToken ct = default)
    {
        await using var _ = await lockService.AcquireTableLockAsync(command.TableId, ct);

        GameTable table;
        GameRound round;
        Shoe? shoe;

        await _uow.BeginTransactionAsync(ct);
        try
        {
            table = await _uow.Tables.FirstOrDefaultAsync(new TableWithConfigurationSpec(command.TableId), ct)
                ?? throw new InvalidOperationException("Table not found.");

            round = await _uow.Rounds.FirstOrDefaultAsync(new GameRoundWithHandsAndBetsSpec(command.RoundId), ct)
                ?? throw new InvalidOperationException("Round not found.");

            round.Cancel();

            // Возвращаем игрокам все нерассчитанные ставки
            var refunds = round.Hands
                .SelectMany(h => h.Bets)
                .Where(b => b.Status == BetStatus.Placed)
                .GroupBy(b => b.PlayerId);

            foreach (var group in refunds)
            {
                var player = await _uow.Players.GetByIdAsync(group.Key, ct);
                player?.AddPayout(group.Sum(b => b.Amount));
            }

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

    private readonly IUnitOfWork _uow = uow;
    private readonly RoundLockService _lockService = lockService;
    private readonly RoundOrchestrator _orchestrator = orchestrator;
}