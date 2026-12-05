using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services;
using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Enums;
using BlackTeam.DAL.Specifications;
using MediatR;

namespace BlackTeam.BLL.Commands;

public sealed record CancelRoundCommand(Guid TableId, Guid RoundId) : IRequest;

public sealed class CancelRoundCommandHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    RoundLockService lockService,
    RoundOrchestrator orchestrator) : IRequestHandler<CancelRoundCommand>
{
    public async Task Handle(CancelRoundCommand command, CancellationToken ct = default)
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

        await uow.BeginTransactionAsync(ct);
        try
        {
            round.Cancel();

            var refunds = round.Hands
                .SelectMany(h => h.Bets)
                .Where(b => b.Status == BetStatus.Placed)
                .GroupBy(b => b.PlayerId);

            foreach (var group in refunds)
            {
                var player = await uow.Players.GetByIdAsync(group.Key, ct);
                player?.AddPayout(group.Sum(b => b.Amount));
                foreach (var bet in group)
                    bet.MarkRefunded();
            }

            await uow.CommitAsync(ct);
        }
        catch
        {
            await uow.RollbackAsync(ct);
            throw;
        }

        await orchestrator.CacheAndBroadcastAsync(table, round, session.CurrentShoe, ct);
    }
}
