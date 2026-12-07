using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;
using BlackTeam.BLL.Options;
using BlackTeam.BLL.Services.Session;
using Microsoft.Extensions.Options;

namespace BlackTeam.BLL.Services.Game;

public sealed class TableTimeoutService(
    IClock clock,
    ITableSessionStore sessionStore,
    TablePresenceService presenceService,
    ITableRoundRunner roundRunner,
    SettlementService settlement,
    IOptions<TableTimeoutOptions> timeouts)
{
    private readonly TableTimeoutOptions _timeouts = timeouts.Value;

    public async Task ProcessTimeoutsAsync(Guid tableId, CancellationToken ct = default)
    {
        var session = sessionStore.Get(tableId);
        if (session is null)
            return;

        var now = clock.UtcNow;
        var expiredPlayerIds = GetExpiredDisconnectedPlayerIds(session, now);

        if (expiredPlayerIds.Count > 0)
        {
            var sessionCleared = await presenceService.RemoveDisconnectedPlayersAsync(tableId, expiredPlayerIds, ct);
            if (sessionCleared)
                return;
        }

        var round = session.CurrentRound;
        if (round is null || !IsRoundTimedOut(round, now))
            return;

        await roundRunner.ExecuteRoundActionAsync(tableId, round.Id, async (ctx, token) =>
        {
            var actionNow = ctx.UtcNow;

            if (ctx.Round.Status == RoundStatus.Betting &&
                actionNow - ctx.Round.PhaseStartedAt >= _timeouts.BettingTimeout)
            {
                if (ctx.Round.PlayerCount >= 2)
                {
                    ctx.Round.CloseBetting(actionNow);
                    ctx.Round.DealInitialCards(ctx.DrawCard, actionNow);
                }
                else
                {
                    await settlement.RefundAllPlacedBetsAsync(ctx.Round, token);
                    ctx.Round.Cancel(actionNow);
                }
            }
            else if (ctx.Round.Status == RoundStatus.PlayerTurn &&
                     ctx.Round.ActiveHand is not null &&
                     actionNow - ctx.Round.PhaseStartedAt >= _timeouts.PlayerTurnTimeout)
            {
                ctx.Round.Stand(actionNow);
            }
        }, ct);
    }

    private List<Guid> GetExpiredDisconnectedPlayerIds(TableSession session, DateTime now)
        => session.GetSeatsSnapshot()
            .Where(s => s.Status == SeatStatus.Disconnected
                        && s.DisconnectedAt.HasValue
                        && now - s.DisconnectedAt.Value >= _timeouts.DisconnectGracePeriod)
            .Select(s => s.PlayerId)
            .ToList();

    private bool IsRoundTimedOut(GameRound round, DateTime now)
        => round.Status switch
        {
            RoundStatus.Betting => now - round.PhaseStartedAt >= _timeouts.BettingTimeout,
            RoundStatus.PlayerTurn => round.ActiveHand is not null &&
                                      now - round.PhaseStartedAt >= _timeouts.PlayerTurnTimeout,
            _ => false
        };
}