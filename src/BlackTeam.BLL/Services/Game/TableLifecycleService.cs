using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;
using BlackTeam.BLL.Options;
using BlackTeam.BLL.Services.Mapping;
using BlackTeam.BLL.Services.Session;
using BlackTeam.DAL.Abstractions;
using Microsoft.Extensions.Options;

namespace BlackTeam.BLL.Services.Game;

public sealed class TableLifecycleService(
    IClock clock,
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    ITableTransactionExecutor transactionExecutor,
    ShoeService shoeService,
    IOptions<TableTimeoutOptions> timeouts,
    PlayerWalletService walletService,
    RoundOrchestrator orchestrator)
{
    private readonly TableTimeoutOptions _timeouts = timeouts.Value;

    public async Task LeaveTableAsync(Guid tableId, Guid playerId, CancellationToken ct = default)
    {
        var session = sessionStore.Get(tableId);
        if (session is null)
            return;

        var table = (await uow.Tables.GetWithConfigurationAsync(tableId, ct))?.ToDomain();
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

        var initialRoundStatus = session.CurrentRound?.Status;
        var table = (await uow.Tables.GetWithConfigurationAsync(tableId, ct))?.ToDomain();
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

        if (!sessionCleared && table is not null && session.CurrentRound is not null)
        {
            if (await ProcessRoundTimeoutInternalAsync(table, session, now, ct))
                tableChanged = true;
        }

        if (tableChanged && table is not null)
        {
            var roundCh = sessionCleared ? null : session.CurrentRound;
            var shoe = sessionCleared ? null : session.CurrentShoe;
            await orchestrator.BroadcastStateAsync(table, roundCh, shoe, ct);
        }

        var roundStatusChanged = sessionCleared || session.CurrentRound?.Status != initialRoundStatus;
        if (anySeatRemoved || roundStatusChanged)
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

        await walletService.CreditPayoutsAsync(refundsByPlayer, ct);

        foreach (var bet in placedBets)
            bet.MarkRefunded();
    }

    private async Task<(bool Removed, bool SessionCleared)> RemovePlayerInternalAsync(
        TableInfo? table,
        TableSession session,
        Guid playerId,
        CancellationToken ct)
    {
        var now = clock.UtcNow;

        var (removed, sessionCleared) = await transactionExecutor.ExecuteAsync(session, async token =>
        {
            var (seatRemoved, remainingSeats) = session.RemoveSeat(playerId);
            if (!seatRemoved)
                return (false, false);

            var round = session.CurrentRound;

            if (remainingSeats.Count == 0)
            {
                if (round is not null && round.Status is not (RoundStatus.Completed or RoundStatus.Cancelled))
                {
                    if (round.Status == RoundStatus.Betting)
                    {
                        await RefundAllPlacedBetsAsync(round, token);
                        round.Cancel(now);
                    }
                    else if (round.Status == RoundStatus.PlayerTurn)
                    {
                        foreach (var activePlayerId in round.Hands
                                     .Where(h => h.Status == HandStatus.Active)
                                     .Select(h => h.PlayerId)
                                     .Distinct()
                                     .ToList())
                        {
                            round.ForfeitPlayerHands(activePlayerId, now);
                        }

                        await orchestrator.CompleteDealerTurnIfNeededAsync(session, table, round, token);
                    }
                    else if (round.Status == RoundStatus.DealerTurn)
                    {
                        await orchestrator.CompleteDealerTurnIfNeededAsync(session, table, round, token);
                    }
                }

                return (true, true);
            }

            if (round is null)
                return (true, false);

            if (round.Status == RoundStatus.Betting)
            {
                await HandleBettingPlayerLeftAsync(table, session, round, playerId, remainingSeats, now, token);
            }
            else if (round.Status == RoundStatus.PlayerTurn)
            {
                round.ForfeitPlayerHands(playerId, now);
                await orchestrator.CompleteDealerTurnIfNeededAsync(session, table, round, token);
            }

            return (true, false);
        }, ct);

        if (sessionCleared)
            sessionStore.Remove(session.TableId);

        return (removed, sessionCleared);
    }

    private async Task HandleBettingPlayerLeftAsync(
        TableInfo? table,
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
            round.WithdrawPlayerBet(playerId, now);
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
                await walletService.CreditPayoutAsync(playerId, refund, ct);
                foreach (var b in placedBets)
                    b.MarkRefunded();
            }

            round.WithdrawPlayerBet(playerId, now);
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
            round.CloseBetting(now);
            round.DealInitialCards(() => shoeService.DrawCard(session, table), now);
            await orchestrator.CompleteDealerTurnIfNeededAsync(session, table, round, ct);
        }
    }

    private async Task<bool> ProcessRoundTimeoutInternalAsync(
        TableInfo table,
        TableSession session,
        DateTime now,
        CancellationToken ct)
    {
        if (!IsRoundTimedOut(session.CurrentRound, now))
            return false;

        return await transactionExecutor.ExecuteAsync(session, async token =>
        {
            var round = session.CurrentRound;
            if (round is null)
                return false;

            var bettingTimedOut = round.Status == RoundStatus.Betting &&
                                  now - round.PhaseStartedAt >= _timeouts.BettingTimeout;
            var turnTimedOut = round.Status == RoundStatus.PlayerTurn &&
                               round.ActiveHand is not null &&
                               now - round.PhaseStartedAt >= _timeouts.PlayerTurnTimeout;

            if (bettingTimedOut)
            {
                if (round.PlayerCount >= 2)
                {
                    round.CloseBetting(now);
                    round.DealInitialCards(() => shoeService.DrawCard(session, table), now);
                    await orchestrator.CompleteDealerTurnIfNeededAsync(session, table, round, token);
                }
                else
                {
                    await RefundAllPlacedBetsAsync(round, token);
                    round.Cancel(now);
                }

                return true;
            }

            if (turnTimedOut)
            {
                round.Stand(now);
                await orchestrator.CompleteDealerTurnIfNeededAsync(session, table, round, token);
                return true;
            }

            return false;
        }, ct);
    }

    private List<Guid> GetExpiredDisconnectedPlayerIds(TableSession session, DateTime now)
        => session.GetSeatsSnapshot()
            .Where(s => s.Status == SeatStatus.Disconnected
                        && s.DisconnectedAt.HasValue
                        && now - s.DisconnectedAt.Value >= _timeouts.DisconnectGracePeriod)
            .Select(s => s.PlayerId)
            .ToList();

    private bool IsRoundTimedOut(GameRound? round, DateTime now)
        => round is not null && round.Status switch
        {
            RoundStatus.Betting => now - round.PhaseStartedAt >= _timeouts.BettingTimeout,
            RoundStatus.PlayerTurn => round.ActiveHand is not null &&
                                      now - round.PhaseStartedAt >= _timeouts.PlayerTurnTimeout,
            _ => false
        };
}