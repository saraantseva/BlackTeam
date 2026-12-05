using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Enums;
using BlackTeam.BLL.Queries;
using BlackTeam.BLL.Services.Game;
using BlackTeam.Contracts;
using BlackTeam.DAL.Abstractions;
using MediatR;

namespace BlackTeam.BLL.Commands.TableCommands;

public sealed record ProcessTableTimeoutsCommand(Guid TableId) : IRequest, ITableCommand;

public sealed class ProcessTableTimeoutsCommandHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    IClock clock,
    TableLifecycleService lifecycleService,
    RoundOrchestrator orchestrator,
    IRealtimeNotifier notifier,
    ISender sender) : IRequestHandler<ProcessTableTimeoutsCommand>
{
    public async Task Handle(ProcessTableTimeoutsCommand command, CancellationToken ct = default)
    {
        var session = sessionStore.Get(command.TableId);
        if (session is null)
            return;

        var now = clock.UtcNow;

        var expiredPlayerIds = session.GetSeatsSnapshot()
            .Where(s => s.Status == SeatStatus.Disconnected
                        && s.DisconnectedAt.HasValue
                        && now - s.DisconnectedAt.Value >= SessionTimeouts.DisconnectGracePeriod)
            .Select(s => s.PlayerId)
            .ToList();

        var currentRound = session.CurrentRound;
        var isRoundTimedOut = currentRound is not null && currentRound.Status switch
        {
            RoundStatus.Betting => now - currentRound.PhaseStartedAt >= SessionTimeouts.BettingTimeout,
            RoundStatus.PlayerTurn => currentRound.ActiveHand is not null &&
                                      now - currentRound.PhaseStartedAt >= SessionTimeouts.PlayerTurnTimeout,
            _ => false
        };

        if (expiredPlayerIds.Count == 0 && !isRoundTimedOut)
            return;

        var table = await uow.Tables.GetWithConfigurationAsync(command.TableId, ct);
        var anySeatRemoved = false;
        var tableChanged = false;
        var roundToBroadcast = session.CurrentRound;
        var shoeToBroadcast = session.CurrentShoe;

        foreach (var playerId in expiredPlayerIds)
        {
            var result = await lifecycleService.RemovePlayerAsync(table, session, playerId, ct);
            if (result.Removed)
            {
                anySeatRemoved = true;
                tableChanged = true;
                roundToBroadcast = result.Round;
                shoeToBroadcast = result.Shoe;
            }

            if (result.SessionCleared)
                break;
        }

        if (sessionStore.Get(command.TableId) is not null &&
            table is not null &&
            session.CurrentRound is { } round)
        {
            if (await lifecycleService.ProcessRoundTimeoutAsync(table, session, round, now, ct))
            {
                tableChanged = true;
                roundToBroadcast = session.CurrentRound;
                shoeToBroadcast = session.CurrentShoe;
            }
        }

        if (tableChanged && table is not null)
        {
            await orchestrator.BroadcastStateAsync(table, roundToBroadcast, shoeToBroadcast, ct);
        }

        if (anySeatRemoved)
        {
            var lobby = await sender.Send(new GetLobbyQuery(), ct);
            await notifier.BroadcastLobbyAsync(lobby, ct);
        }
    }
}
