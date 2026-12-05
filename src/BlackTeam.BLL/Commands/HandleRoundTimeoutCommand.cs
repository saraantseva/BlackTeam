using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services;
using BlackTeam.Contracts;
using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Enums;
using BlackTeam.DAL.Enums2;
using BlackTeam.DAL.Specifications;
using MediatR;

namespace BlackTeam.BLL.Commands.HandleRoundTimeout;

public sealed record HandleRoundTimeoutCommand(Guid TableId, Guid RoundId) : IRequest;

public sealed class HandleRoundTimeoutCommandHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    IClock clock,
    RoundLockService lockService,
    ShoeService shoeService,
    RoundOrchestrator orchestrator) : IRequestHandler<HandleRoundTimeoutCommand>
{
    public async Task Handle(HandleRoundTimeoutCommand command, CancellationToken ct = default)
    {
        await using var _ = await lockService.AcquireTableLockAsync(command.TableId, ct);

        var session = sessionStore.Get(command.TableId);
        var round = session?.CurrentRound;
        if (session is null || round is null || round.Id != command.RoundId)
            return;

        var table = await uow.Tables.FirstOrDefaultAsync(
            new TableWithConfigurationSpec(command.TableId, asNoTracking: true), ct);
        if (table is null) return;

        var shoe = shoeService.GetOrCreateShoe(session, table);
        var now = clock.UtcNow;
        var changed = false;

        await uow.BeginTransactionAsync(ct);
        try
        {
            if (round.Status == RoundStatus.Betting &&
                now - round.PhaseStartedAt >= SessionTimeouts.BettingTimeout)
            {
                if (round.PlayerCount >= 2)
                {
                    round.CloseBetting();
                    round.DealInitialCards(shoe.Draw);
                    await orchestrator.CompleteDealerTurnIfNeededAsync(session, round, shoe, ct);
                }
                else
                {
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

                    round.Cancel();
                }

                changed = true;
            }
            else if (round.Status == RoundStatus.PlayerTurn &&
                     round.ActiveHand is not null &&
                     now - round.PhaseStartedAt >= SessionTimeouts.PlayerTurnTimeout)
            {
                round.Stand();
                await orchestrator.CompleteDealerTurnIfNeededAsync(session, round, shoe, ct);
                changed = true;
            }

            await uow.CommitAsync(ct);
        }
        catch
        {
            await uow.RollbackAsync(ct);
            throw;
        }

        if (changed)
        {
            await orchestrator.CacheAndBroadcastAsync(table, round, shoe, ct);
        }
    }
}
