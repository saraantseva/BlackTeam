using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Queries;
using BlackTeam.BLL.Services;
using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Entities2;
using BlackTeam.DAL.Enums;
using BlackTeam.DAL.Enums2;
using BlackTeam.DAL.Specifications;
using MediatR;

namespace BlackTeam.BLL.Commands;

public sealed record LeaveTableCommand(Guid TableId, Guid PlayerId) : IRequest;

public sealed class LeaveTableCommandHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    RoundLockService lockService,
    TableManager tableManager,
    ShoeService shoeService,
    RoundOrchestrator orchestrator,
    IRealtimeNotifier notifier,
    ISender sender) : IRequestHandler<LeaveTableCommand>
{
    public async Task Handle(LeaveTableCommand command, CancellationToken ct = default)
    {
        await using var _ = await lockService.AcquireTableLockAsync(command.TableId, ct);

        var (removed, remainingSeats) = tableManager.Leave(command.TableId, command.PlayerId);
        if (!removed) return;

        var table = await uow.Tables.FirstOrDefaultAsync(
            new TableWithConfigurationSpec(command.TableId, asNoTracking: true), ct);
        var session = sessionStore.Get(command.TableId);

        GameRound? roundToBroadcast = session?.CurrentRound;
        Shoe? shoeToBroadcast = session?.CurrentShoe;

        if (session is not null)
        {
            await uow.BeginTransactionAsync(ct);
            try
            {
                var round = session.CurrentRound;
                var shoe = session.CurrentShoe;

                if (remainingSeats.Count == 0)
                {
                    if (round is not null && round.Status is not (RoundStatus.Completed or RoundStatus.Cancelled))
                    {
                        await RefundAllPlacedBetsAsync(round, ct);
                    }

                    sessionStore.Remove(command.TableId);
                    roundToBroadcast = null;
                    shoeToBroadcast = null;
                }
                else if (round is not null)
                {
                    if (round.Status == RoundStatus.Betting)
                    {
                        var hand = round.Hands.FirstOrDefault(h => h.PlayerId == command.PlayerId);
                        if (hand is not null)
                        {
                            var placedBets = hand.Bets.Where(b => b.Status == BetStatus.Placed).ToList();
                            var refund = placedBets.Sum(b => b.Amount);
                            if (refund > 0)
                            {
                                var player = await uow.Players.GetByIdAsync(command.PlayerId, ct);
                                player?.AddPayout(refund);
                                foreach (var b in placedBets)
                                    b.MarkRefunded();
                            }

                            round.Hands.Remove(hand);
                        }

                        if (remainingSeats.Count < 2)
                        {
                            await RefundAllPlacedBetsAsync(round, ct);
                            round.Cancel();
                        }
                        else if (table is not null)
                        {
                            var activeIds = remainingSeats
                                .Where(s => s.Status == SeatStatus.Active)
                                .Select(s => s.PlayerId)
                                .ToHashSet();
                            var betIds = round.Hands.Select(h => h.PlayerId).ToHashSet();

                            if (activeIds.Count >= 2 && activeIds.All(betIds.Contains))
                            {
                                shoe ??= shoeService.GetOrCreateShoe(session, table);
                                shoeToBroadcast = shoe;
                                round.CloseBetting();
                                round.DealInitialCards(shoe.Draw);
                                await orchestrator.CompleteDealerTurnIfNeededAsync(session, round, shoe, ct);
                            }
                        }
                    }
                    else if (round.Status == RoundStatus.PlayerTurn && shoe is not null)
                    {
                        while (round.Status == RoundStatus.PlayerTurn &&
                               round.ActiveHand?.PlayerId == command.PlayerId)
                        {
                            round.Stand();
                        }

                        await orchestrator.CompleteDealerTurnIfNeededAsync(session, round, shoe, ct);
                    }
                }

                await uow.CommitAsync(ct);
            }
            catch
            {
                await uow.RollbackAsync(ct);
                throw;
            }
        }

        if (table is not null)
        {
            await orchestrator.CacheAndBroadcastAsync(table, roundToBroadcast, shoeToBroadcast, ct);
        }

        var lobby = await sender.Send(new GetLobbyQuery(), ct);
        await notifier.BroadcastLobbyAsync(lobby, ct);
    }

    private async Task RefundAllPlacedBetsAsync(GameRound round, CancellationToken ct)
    {
        var refunds = round.Hands
            .SelectMany(h => h.Bets)
            .Where(b => b.Status == BetStatus.Placed)
            .GroupBy(b => b.PlayerId);

        foreach (var group in refunds)
        {
            var p = await uow.Players.GetByIdAsync(group.Key, ct);
            p?.AddPayout(group.Sum(b => b.Amount));
            foreach (var b in group)
                b.MarkRefunded();
        }
    }
}
