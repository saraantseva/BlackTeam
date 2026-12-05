using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services;
using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Entities2;
using BlackTeam.DAL.Specifications;

namespace BlackTeam.BLL.Commands;

internal static class PlayerActionHelper
{
    public static async Task ExecuteAsync(
        IUnitOfWork uow,
        ITableSessionStore sessionStore,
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

        var table = await uow.Tables.FirstOrDefaultAsync(
            new TableWithConfigurationSpec(tableId, asNoTracking: true), ct)
            ?? throw new InvalidOperationException("Table not found.");

        var session = sessionStore.Get(tableId)
            ?? throw new InvalidOperationException("Table session not found.");

        var round = session.CurrentRound;
        if (round is null || round.Id != roundId)
            throw new InvalidOperationException("Round not found.");

        var activeHand = round.ActiveHand
            ?? throw new InvalidOperationException("No active hand.");

        if (activeHand.Id != handId || activeHand.PlayerId != playerId)
            throw new InvalidOperationException("It is not your turn for this hand.");

        var shoe = session.CurrentShoe
            ?? throw new InvalidOperationException("Shoe not found.");

        await uow.BeginTransactionAsync(ct);
        try
        {
            await action(round, shoe);
            await orchestrator.CompleteDealerTurnIfNeededAsync(session, round, shoe, ct);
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
