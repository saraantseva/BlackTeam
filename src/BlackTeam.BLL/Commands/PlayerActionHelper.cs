using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Services;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Specifications;

namespace BlackTeam.BLL.Commands;

internal static class PlayerActionHelper
{
    public static async Task ExecuteAsync(
        IUnitOfWork uow,
        RoundLockService lockService,
        RoundOrchestrator orchestrator,
        Guid tableId,
        Guid roundId,
        Guid playerId,
        Guid handId,
        Func<GameRound, Shoe, Task> action,
        CancellationToken ct)
    {
        await using var _ = await lockService.AcquireTableLockAsync(tableId, ct);

        GameTable table;
        GameRound round;
        Shoe shoe;

        await uow.BeginTransactionAsync(ct);
        try
        {
            table = await uow.Tables.FirstOrDefaultAsync(new TableWithConfigurationSpec(tableId), ct)
                ?? throw new InvalidOperationException("Table not found.");

            round = await uow.Rounds.FirstOrDefaultAsync(new GameRoundWithHandsAndBetsSpec(roundId), ct)
                ?? throw new InvalidOperationException("Round not found.");

            if (round.TableId != tableId)
                throw new InvalidOperationException("Round does not belong to this table.");

            var activeHand = round.ActiveHand
                ?? throw new InvalidOperationException("No active hand.");

            if (activeHand.Id != handId || activeHand.PlayerId != playerId)
                throw new InvalidOperationException("It is not your turn for this hand.");

            shoe = await uow.Shoes.GetByIdAsync(round.ShoeId, ct)
                ?? throw new InvalidOperationException("Shoe not found.");

            await action(round, shoe);

            await orchestrator.CompleteDealerTurnIfNeededAsync(round, shoe, ct);
            await uow.CommitAsync(ct);
        }
        catch
        {
            await uow.RollbackAsync(ct);
            throw;
        }

        await orchestrator.CacheAndBroadcastAsync(table, round, shoe, ct);
    }
}