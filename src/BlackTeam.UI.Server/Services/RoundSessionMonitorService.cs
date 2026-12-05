using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Commands;
using BlackTeam.BLL.Commands.HandleRoundTimeout;
using BlackTeam.Contracts;
using BlackTeam.DAL.Enums2;
using MediatR;

namespace BlackTeam.UI.Server.Services;

public sealed class RoundSessionMonitorService(
    IServiceScopeFactory scopeFactory,
    ITableSessionStore sessionStore,
    IClock clock,
    ILogger<RoundSessionMonitorService> logger) : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TickInterval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await ProcessExpiredSessionsAndRoundsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error in RoundSessionMonitorService tick.");
            }
        }
    }

    private async Task ProcessExpiredSessionsAndRoundsAsync(CancellationToken ct)
    {
        var sessions = sessionStore.GetAllSnapshot();
        if (sessions.Count == 0) return;

        await using var scope = scopeFactory.CreateAsyncScope();
        var leaveHandler = scope.ServiceProvider.GetRequiredService<IRequestHandler<LeaveTableCommand>>();
        var timeoutHandler = scope.ServiceProvider.GetRequiredService<IRequestHandler<HandleRoundTimeoutCommand>>();

        var now = clock.UtcNow;

        foreach (var session in sessions)
        {
            var expiredSeats = session.Seats
                .Where(s => s.Status == SeatStatus.Disconnected
                         && s.DisconnectedAt.HasValue
                         && now - s.DisconnectedAt.Value >= SessionTimeouts.DisconnectGracePeriod)
                .Select(s => s.PlayerId)
                .ToList();

            foreach (var playerId in expiredSeats)
            {
                try
                {
                    await leaveHandler.Handle(new LeaveTableCommand(session.TableId, playerId), ct);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Failed to expire seat for Player {PlayerId} on Table {TableId}.",
                        playerId, session.TableId);
                }
            }

            var round = session.CurrentRound;
            if (round is null) continue;

            var timedOut = round.Status switch
            {
                RoundStatus.Betting => now - round.PhaseStartedAt >= SessionTimeouts.BettingTimeout,
                RoundStatus.PlayerTurn => now - round.PhaseStartedAt >= SessionTimeouts.PlayerTurnTimeout,
                _ => false
            };

            if (!timedOut) continue;

            try
            {
                await timeoutHandler.Handle(new HandleRoundTimeoutCommand(session.TableId, round.Id), ct);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to handle timeout for Round {RoundId} on Table {TableId}.",
                    round.Id, session.TableId);
            }
        }
    }
}
