using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;
using BlackTeam.BLL.Services.Mapping;
using BlackTeam.BLL.Services.Session;
using BlackTeam.DAL.Abstractions;

namespace BlackTeam.BLL.Services.Game;

public sealed class TablePresenceService(
    IClock clock,
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    ITableTransactionExecutor transactionExecutor,
    ShoeService shoeService,
    SettlementService settlement,
    RoundOrchestrator orchestrator,
    ITableBroadcaster broadcaster)
{
    public async Task LeaveTableAsync(Guid tableId, Guid playerId, CancellationToken ct = default)
    {
        var session = sessionStore.Get(tableId);
        if (session is null)
            return;

        var table = (await uow.Tables.GetWithConfigurationAsync(tableId, ct))?.ToDomain();
        var (removed, sessionCleared) = await RemovePlayerAsync(table, session, playerId, ct);
        if (!removed)
            return;

        if (table is not null)
        {
            var round = sessionCleared ? null : session.CurrentRound;
            var shoe = sessionCleared ? null : session.CurrentShoe;
            await broadcaster.BroadcastStateAsync(table, round, shoe, ct);
        }

        await broadcaster.BroadcastLobbyAsync(ct);
    }

    public async Task<(bool Removed, bool SessionCleared)> RemovePlayerAsync(
        TableInfo? table,
        TableSession session,
        Guid playerId,
        CancellationToken ct = default)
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
                        await settlement.RefundAllPlacedBetsAsync(round, token);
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
            await settlement.RefundAllPlacedBetsAsync(round, ct);
            round.WithdrawPlayerBet(playerId, now);
            round.Cancel(now);
            return;
        }

        var hand = round.Hands.FirstOrDefault(h => h.PlayerId == playerId);
        if (hand is not null)
        {
            await settlement.RefundHandAsync(hand, ct);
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

    public async Task<bool> RemoveDisconnectedPlayersAsync(
    Guid tableId,
    IReadOnlyCollection<Guid> playerIds,
    CancellationToken ct = default)
    {
        var session = sessionStore.Get(tableId);
        if (session is null || playerIds.Count == 0)
            return false;

        var table = (await uow.Tables.GetWithConfigurationAsync(tableId, ct))?.ToDomain();
        var anyRemoved = false;
        var sessionCleared = false;

        foreach (var playerId in playerIds)
        {
            var (removed, cleared) = await RemovePlayerAsync(table, session, playerId, ct);
            if (removed)
                anyRemoved = true;

            if (cleared)
            {
                sessionCleared = true;
                break;
            }
        }

        if (anyRemoved)
        {
            if (table is not null)
            {
                var round = sessionCleared ? null : session.CurrentRound;
                var shoe = sessionCleared ? null : session.CurrentShoe;
                await broadcaster.BroadcastStateAsync(table, round, shoe, ct);
            }

            await broadcaster.BroadcastLobbyAsync(ct);
        }

        return sessionCleared;
    }
}