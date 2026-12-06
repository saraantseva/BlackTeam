using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services.Game;
using BlackTeam.BLL.Services.Session;
using BlackTeam.DAL.Abstractions;
using MediatR;

namespace BlackTeam.BLL.Behaviors;

internal sealed class TableRoundTransactionBehavior<TRequest, TResponse>(
    IUnitOfWork uow,
    IClock clock,
    ITableSessionStore sessionStore,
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

        var table = await uow.Tables.GetWithConfigurationAsync(roundCommand.TableId, ct)
            ?? throw new InvalidOperationException("Table not found.");

        var session = sessionStore.Get(roundCommand.TableId)
            ?? throw new InvalidOperationException("Table session not found.");

        var round = session.CurrentRound;
        if (round is null || round.Id != roundCommand.RoundId)
            throw new InvalidOperationException("Round not found.");

        if (request is IPlayerTurnCommand turnCommand)
        {
            var activeHand = round.ActiveHand
                ?? throw new InvalidOperationException("No active hand.");

            if (activeHand.Id != turnCommand.HandId || activeHand.PlayerId != turnCommand.PlayerId)
                throw new InvalidOperationException("It is not your turn for this hand.");
        }

        var shoe = session.CurrentShoe ?? shoeService.GetOrCreateShoe(session, table);

        context.Initialize(table, session, round, shoe, clock.UtcNow);

        var snapshot = session.CreateSnapshot();

        TResponse response;
        await uow.BeginTransactionAsync(ct);
        try
        {
            response = await next();
            await orchestrator.CompleteDealerTurnIfNeededAsync(session, round, shoe, ct);
            await uow.CommitAsync(ct);
        }
        catch
        {
            session.RestoreSnapshot(snapshot);
            await uow.RollbackAsync(ct);
            throw;
        }

        if (context.ShouldBroadcast)
        {
            await orchestrator.BroadcastStateAsync(table, round, shoe, ct);
        }

        return response;
    }
}
