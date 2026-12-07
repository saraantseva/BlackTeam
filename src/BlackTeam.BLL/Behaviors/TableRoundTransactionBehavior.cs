using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services.Game;
using BlackTeam.BLL.Services.Mapping;
using BlackTeam.BLL.Services.Session;
using BlackTeam.DAL.Abstractions;
using MediatR;

namespace BlackTeam.BLL.Behaviors;

internal sealed class TableRoundTransactionBehavior<TRequest, TResponse>(
    IUnitOfWork uow,
    IClock clock,
    ITableSessionStore sessionStore,
    ITableTransactionExecutor transactionExecutor,
    ShoeService shoeService,
    RoundOrchestrator orchestrator,
    TableExecutionContext context) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        if (request is not ITableRoundCommand roundCommand)
            return await next();

        var table = (await uow.Tables.GetWithConfigurationAsync(roundCommand.TableId, ct))?.ToDomain()
            ?? throw new InvalidOperationException("Table not found.");

        var session = sessionStore.Get(roundCommand.TableId)
            ?? throw new InvalidOperationException("Table session not found.");

        var (response, round, initialStatus) = await transactionExecutor.ExecuteAsync(session, async token =>
        {
            var currentRound = session.CurrentRound;
            if (currentRound is null || currentRound.Id != roundCommand.RoundId)
                throw new InvalidOperationException("Round not found.");

            var statusBefore = currentRound.Status;

            if (request is IPlayerTurnCommand turnCommand)
            {
                var activeHand = currentRound.ActiveHand
                    ?? throw new InvalidOperationException("No active hand.");

                if (activeHand.Id != turnCommand.HandId || activeHand.PlayerId != turnCommand.PlayerId)
                    throw new InvalidOperationException("It is not your turn for this hand.");
            }

            var shoe = session.CurrentShoe ?? shoeService.GetOrCreateShoe(session, table);
            context.Initialize(table, session, currentRound, shoe, () => shoeService.DrawCard(session, table), clock.UtcNow);

            var result = await next();
            await orchestrator.CompleteDealerTurnIfNeededAsync(session, table, currentRound, token);
            return (result, currentRound, statusBefore);
        }, ct);

        if (context.ShouldBroadcast)
        {
            await orchestrator.BroadcastStateAsync(table, round, session.CurrentShoe, ct);
            if (round.Status != initialStatus)
            {
                await orchestrator.BroadcastLobbyAsync(ct);
            }
        }

        return response;
    }
}