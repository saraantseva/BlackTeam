using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;
using BlackTeam.BLL.Services.Session;
using BlackTeam.Contracts;
using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Entities;

namespace BlackTeam.BLL.Services.Game;

public sealed class TableLifecycleService(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    TableManager tableManager,
    ShoeService shoeService,
    RoundOrchestrator orchestrator)
{
    public async Task<(bool Removed, bool SessionCleared, GameRound? Round, Shoe? Shoe)> RemovePlayerAsync(
        GameTable? table,
        TableSession session,
        Guid playerId,
        CancellationToken ct = default)
    {
        var snapshot = session.CreateSnapshot();
        var sessionCleared = false;
        GameRound? roundToBroadcast = session.CurrentRound;
        Shoe? shoeToBroadcast = session.CurrentShoe;

        await uow.BeginTransactionAsync(ct);
        try
        {
            var (removed, remainingSeats) = tableManager.Leave(session.TableId, playerId);
            if (!removed)
            {
                await uow.RollbackAsync(ct);
                return (false, false, session.CurrentRound, session.CurrentShoe);
            }

            var round = session.CurrentRound;
            var shoe = session.CurrentShoe;

            if (remainingSeats.Count == 0)
            {
                if (round is not null && round.Status is not (RoundStatus.Completed or RoundStatus.Cancelled))
                    await RefundAllPlacedBetsAsync(round, ct);

                sessionCleared = true;
                roundToBroadcast = null;
                shoeToBroadcast = null;
            }
            else if (round is not null)
            {
                if (round.Status == RoundStatus.Betting)
                {
                    var hand = round.Hands.FirstOrDefault(h => h.PlayerId == playerId);
                    if (hand is not null)
                    {
                        var placedBets = hand.Bets.Where(b => b.Status == BetStatus.Placed).ToList();
                        var refund = placedBets.Sum(b => b.Amount);
                        if (refund > 0)
                        {
                            var player = await uow.Players.GetByIdAsync(playerId, ct);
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
                    round.ForfeitPlayerHands(playerId);
                    await orchestrator.CompleteDealerTurnIfNeededAsync(session, round, shoe, ct);
                }
            }

            await uow.CommitAsync(ct);

            if (sessionCleared)
                sessionStore.Remove(session.TableId);

            return (true, sessionCleared, roundToBroadcast, shoeToBroadcast);
        }
        catch
        {
            session.RestoreSnapshot(snapshot);
            await uow.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<bool> ProcessRoundTimeoutAsync(
        GameTable table,
        TableSession session,
        GameRound round,
        DateTime utcNow,
        CancellationToken ct = default)
    {
        var bettingTimedOut = round.Status == RoundStatus.Betting &&
                              utcNow - round.PhaseStartedAt >= SessionTimeouts.BettingTimeout;
        var turnTimedOut = round.Status == RoundStatus.PlayerTurn &&
                           round.ActiveHand is not null &&
                           utcNow - round.PhaseStartedAt >= SessionTimeouts.PlayerTurnTimeout;

        if (!bettingTimedOut && !turnTimedOut)
            return false;

        var snapshot = session.CreateSnapshot();
        var shoe = shoeService.GetOrCreateShoe(session, table);

        await uow.BeginTransactionAsync(ct);
        try
        {
            if (bettingTimedOut)
            {
                if (round.PlayerCount >= 2)
                {
                    round.CloseBetting();
                    round.DealInitialCards(shoe.Draw);
                    await orchestrator.CompleteDealerTurnIfNeededAsync(session, round, shoe, ct);
                }
                else
                {
                    await RefundAllPlacedBetsAsync(round, ct);
                    round.Cancel();
                }
            }
            else if (turnTimedOut)
            {
                round.Stand();
                await orchestrator.CompleteDealerTurnIfNeededAsync(session, round, shoe, ct);
            }

            await uow.CommitAsync(ct);
            return true;
        }
        catch
        {
            session.RestoreSnapshot(snapshot);
            await uow.RollbackAsync(ct);
            throw;
        }
    }

    public async Task RefundAllPlacedBetsAsync(GameRound round, CancellationToken ct = default)
    {
        var placedBets = round.Hands
            .SelectMany(h => h.Bets)
            .Where(b => b.Status == BetStatus.Placed)
            .ToList();

        if (placedBets.Count == 0)
            return;

        var refundsByPlayer = placedBets
            .GroupBy(b => b.PlayerId)
            .ToDictionary(g => g.Key, g => g.Sum(b => b.Amount));

        var players = await uow.Players.GetByIdsAsync(refundsByPlayer.Keys, asNoTracking: false, ct);
        foreach (var player in players)
        {
            if (refundsByPlayer.TryGetValue(player.Id, out var refund))
                player.AddPayout(refund);
        }

        foreach (var bet in placedBets)
            bet.MarkRefunded();
    }
}
