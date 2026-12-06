using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;
using BlackTeam.BLL.Services.Session;
using BlackTeam.Contracts;
using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Entities;

namespace BlackTeam.BLL.Services.Game;

public sealed class TableLifecycleService(
    IClock clock,
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    ShoeService shoeService,
    RoundOrchestrator orchestrator)
{
    public async Task LeaveTableAsync(Guid tableId, Guid playerId, CancellationToken ct = default)
    {
        var session = sessionStore.Get(tableId);
        if (session is null)
            return;

        var table = await uow.Tables.GetWithConfigurationAsync(tableId, ct);
        var (removed, sessionCleared) = await RemovePlayerInternalAsync(table, session, playerId, ct);
        if (!removed)
            return;

        if (table is not null)
        {
            var round = sessionCleared ? null : session.CurrentRound;
            var shoe = sessionCleared ? null : session.CurrentShoe;
            await orchestrator.BroadcastStateAsync(table, round, shoe, ct);
        }

        await orchestrator.BroadcastLobbyAsync(ct);
    }

    public async Task ProcessTimeoutsAsync(Guid tableId, CancellationToken ct = default)
    {
        var session = sessionStore.Get(tableId);
        if (session is null)
            return;

        var now = clock.UtcNow;
        var expiredPlayerIds = GetExpiredDisconnectedPlayerIds(session, now);
        var isRoundTimedOut = IsRoundTimedOut(session.CurrentRound, now);

        if (expiredPlayerIds.Count == 0 && !isRoundTimedOut)
            return;

        var table = await uow.Tables.GetWithConfigurationAsync(tableId, ct);
        var anySeatRemoved = false;
        var tableChanged = false;
        var sessionCleared = false;

        foreach (var playerId in expiredPlayerIds)
        {
            var (removed, cleared) = await RemovePlayerInternalAsync(table, session, playerId, ct);
            if (removed)
            {
                anySeatRemoved = true;
                tableChanged = true;
            }

            if (cleared)
            {
                sessionCleared = true;
                break;
            }
        }

        if (!sessionCleared && table is not null && session.CurrentRound is { } round)
        {
            if (await ProcessRoundTimeoutInternalAsync(table, session, round, now, ct))
                tableChanged = true;
        }

        if (tableChanged && table is not null)
        {
            var roundCh = sessionCleared ? null : session.CurrentRound;
            var shoe = sessionCleared ? null : session.CurrentShoe;
            await orchestrator.BroadcastStateAsync(table, roundCh, shoe, ct);
        }

        if (anySeatRemoved)
            await orchestrator.BroadcastLobbyAsync(ct);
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

    private async Task<(bool Removed, bool SessionCleared)> RemovePlayerInternalAsync(
        GameTable? table,
        TableSession session,
        Guid playerId,
        CancellationToken ct)
    {
        var removed = false;
        var sessionCleared = false;
        var now = clock.UtcNow;

        await ExecuteInTransactionAsync(session, async () =>
        {
            var (seatRemoved, remainingSeats) = session.RemoveSeat(playerId);
            if (!seatRemoved)
                return;

            removed = true;
            var round = session.CurrentRound;

            if (remainingSeats.Count == 0)
            {
                if (round is not null && round.Status is not (RoundStatus.Completed or RoundStatus.Cancelled))
                    await RefundAllPlacedBetsAsync(round, ct);

                sessionCleared = true;
                return;
            }

            if (round is null)
                return;

            if (round.Status == RoundStatus.Betting)
            {
                await HandleBettingPlayerLeftAsync(table, session, round, playerId, remainingSeats, now, ct);
            }
            else if (round.Status == RoundStatus.PlayerTurn && session.CurrentShoe is { } shoe)
            {
                round.ForfeitPlayerHands(playerId, now);
                await orchestrator.CompleteDealerTurnIfNeededAsync(session, round, shoe, ct);
            }
        }, ct);

        if (sessionCleared)
            sessionStore.Remove(session.TableId);

        return (removed, sessionCleared);
    }

    private async Task HandleBettingPlayerLeftAsync(
        GameTable? table,
        TableSession session,
        GameRound round,
        Guid playerId,
        IReadOnlyList<TableSeat> remainingSeats,
        DateTime now,
        CancellationToken ct)
    {
        if (remainingSeats.Count < 2)
        {
            await RefundAllPlacedBetsAsync(round, ct);
            round.Hands.RemoveAll(h => h.PlayerId == playerId);
            round.Cancel(now);
            return;
        }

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

        if (table is null)
            return;

        var activeIds = remainingSeats
            .Where(s => s.Status == SeatStatus.Active)
            .Select(s => s.PlayerId)
            .ToHashSet();
        var betIds = round.Hands.Select(h => h.PlayerId).ToHashSet();

        if (activeIds.Count >= 2 && activeIds.All(betIds.Contains))
        {
            var shoe = session.CurrentShoe ?? shoeService.GetOrCreateShoe(session, table);
            round.CloseBetting(now);
            round.DealInitialCards(shoe.Draw, now);
            await orchestrator.CompleteDealerTurnIfNeededAsync(session, round, shoe, ct);
        }
    }

    private async Task<bool> ProcessRoundTimeoutInternalAsync(
        GameTable table,
        TableSession session,
        GameRound round,
        DateTime now,
        CancellationToken ct)
    {
        var bettingTimedOut = round.Status == RoundStatus.Betting &&
                              now - round.PhaseStartedAt >= SessionTimeouts.BettingTimeout;
        var turnTimedOut = round.Status == RoundStatus.PlayerTurn &&
                           round.ActiveHand is not null &&
                           now - round.PhaseStartedAt >= SessionTimeouts.PlayerTurnTimeout;

        if (!bettingTimedOut && !turnTimedOut)
            return false;

        var shoe = session.CurrentShoe ?? shoeService.GetOrCreateShoe(session, table);

        await ExecuteInTransactionAsync(session, async () =>
        {
            if (bettingTimedOut)
            {
                if (round.PlayerCount >= 2)
                {
                    round.CloseBetting(now);
                    round.DealInitialCards(shoe.Draw, now);
                    await orchestrator.CompleteDealerTurnIfNeededAsync(session, round, shoe, ct);
                }
                else
                {
                    await RefundAllPlacedBetsAsync(round, ct);
                    round.Cancel(now);
                }
            }
            else if (turnTimedOut)
            {
                round.Stand(now);
                await orchestrator.CompleteDealerTurnIfNeededAsync(session, round, shoe, ct);
            }
        }, ct);

        return true;
    }

    private async Task ExecuteInTransactionAsync(
        TableSession session,
        Func<Task> action,
        CancellationToken ct)
    {
        var snapshot = session.CreateSnapshot();

        await uow.BeginTransactionAsync(ct);
        try
        {
            await action();
            await uow.CommitAsync(ct);
        }
        catch
        {
            session.RestoreSnapshot(snapshot);
            await uow.RollbackAsync(ct);
            throw;
        }
    }

    private static List<Guid> GetExpiredDisconnectedPlayerIds(TableSession session, DateTime now)
        => session.GetSeatsSnapshot()
            .Where(s => s.Status == SeatStatus.Disconnected
                        && s.DisconnectedAt.HasValue
                        && now - s.DisconnectedAt.Value >= SessionTimeouts.DisconnectGracePeriod)
            .Select(s => s.PlayerId)
            .ToList();

    private static bool IsRoundTimedOut(GameRound? round, DateTime now)
        => round is not null && round.Status switch
        {
            RoundStatus.Betting => now - round.PhaseStartedAt >= SessionTimeouts.BettingTimeout,
            RoundStatus.PlayerTurn => round.ActiveHand is not null &&
                                      now - round.PhaseStartedAt >= SessionTimeouts.PlayerTurnTimeout,
            _ => false
        };
}