using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services.Mapping;
using BlackTeam.DAL.Abstractions;

namespace BlackTeam.BLL.Services.Game;

internal sealed class TableRoundRunner(
    IUnitOfWork uow,
    IClock clock,
    ITableSessionStore sessionStore,
    ITableTransactionExecutor transactionExecutor,
    ShoeService shoeService,
    RoundOrchestrator orchestrator,
    ITableBroadcaster broadcaster) : ITableRoundRunner
{
    public Task ExecuteRoundActionAsync(
        Guid tableId,
        Guid roundId,
        Func<TableRoundContext, CancellationToken, Task> action,
        CancellationToken ct = default)
        => ExecuteCoreAsync(
            tableId,
            roundId,
            validateTurn: null,
            (ctx, token) => action(ctx, token),
            ct);

    public Task ExecutePlayerTurnAsync(
        Guid tableId,
        Guid roundId,
        Guid playerId,
        Guid handId,
        Func<PlayerTurnContext, CancellationToken, Task> action,
        CancellationToken ct = default)
        => ExecuteCoreAsync(
            tableId,
            roundId,
            round =>
            {
                var activeHand = round.ActiveHand
                    ?? throw new InvalidOperationException("No active hand.");

                if (activeHand.Id != handId || activeHand.PlayerId != playerId)
                    throw new InvalidOperationException("It is not your turn for this hand.");
            },
            (ctx, token) => action(new PlayerTurnContext(ctx.Round, ctx.DrawCard, ctx.UtcNow), token),
            ct);

    private async Task ExecuteCoreAsync(
        Guid tableId,
        Guid roundId,
        Action<Entities.GameRound>? validateTurn,
        Func<TableRoundContext, CancellationToken, Task> action,
        CancellationToken ct)
    {
        var table = (await uow.Tables.GetWithConfigurationAsync(tableId, ct))?.ToDomain()
            ?? throw new InvalidOperationException("Table not found.");

        var session = sessionStore.Get(tableId)
            ?? throw new InvalidOperationException("Table session not found.");

        var (round, initialStatus) = await transactionExecutor.ExecuteAsync(session, async token =>
        {
            var currentRound = session.CurrentRound;
            if (currentRound is null || currentRound.Id != roundId)
                throw new InvalidOperationException("Round not found.");

            var statusBefore = currentRound.Status;
            validateTurn?.Invoke(currentRound);

            if (session.CurrentShoe is null)
                shoeService.GetOrCreateShoe(session, table);

            var context = new TableRoundContext(
                table,
                session,
                currentRound,
                () => shoeService.DrawCard(session, table),
                clock.UtcNow);

            await action(context, token);
            await orchestrator.CompleteDealerTurnIfNeededAsync(session, table, currentRound, token);
            return (currentRound, statusBefore);
        }, ct);

        await broadcaster.BroadcastStateAsync(table, round, session.CurrentShoe, ct);
        if (round.Status != initialStatus)
        {
            await broadcaster.BroadcastLobbyAsync(ct);
        }
    }
}