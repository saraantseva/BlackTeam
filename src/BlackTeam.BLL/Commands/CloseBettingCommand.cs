using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services;
using BlackTeam.DAL.Specifications;
using MediatR;

namespace BlackTeam.BLL.Commands;

public sealed record CloseBettingCommand(Guid TableId, Guid RoundId) : IRequest;

public sealed class CloseBettingCommandHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    RoundLockService lockService,
    ShoeService shoeService,
    RoundOrchestrator orchestrator) : IRequestHandler<CloseBettingCommand>
{
    public async Task Handle(CloseBettingCommand command, CancellationToken ct = default)
    {
        await using var _ = await lockService.AcquireTableLockAsync(command.TableId, ct);

        var table = await uow.Tables.FirstOrDefaultAsync(
            new TableWithConfigurationSpec(command.TableId, asNoTracking: true), ct)
            ?? throw new InvalidOperationException("Table not found.");

        var session = sessionStore.Get(command.TableId)
            ?? throw new InvalidOperationException("Table session not found.");

        var round = session.CurrentRound;
        if (round is null || round.Id != command.RoundId)
            throw new InvalidOperationException("Round not found.");

        if (round.PlayerCount < 2)
            throw new InvalidOperationException("At least 2 players must place bets.");

        var shoe = shoeService.GetOrCreateShoe(session, table);

        await uow.BeginTransactionAsync(ct);
        try
        {
            round.CloseBetting();
            round.DealInitialCards(shoe.Draw);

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
