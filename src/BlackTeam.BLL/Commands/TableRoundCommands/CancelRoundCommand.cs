using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Services.Game;
using MediatR;

namespace BlackTeam.BLL.Commands.TableRoundCommands
{
    public sealed record CancelRoundCommand(
        Guid TableId,
        Guid RoundId,
        Guid CallerPlayerId) : ITableRoundCommand;

    public sealed class CancelRoundCommandHandler(
        ITableExecutionContext tec,
        TableLifecycleService lifecycleService) : IRequestHandler<CancelRoundCommand>
    {
        public async Task Handle(CancelRoundCommand command, CancellationToken ct = default)
        {
            var host = tec.Session.GetActiveHostSeat();
            if (host is null || host.PlayerId != command.CallerPlayerId)
                throw new InvalidOperationException("Only the table host can cancel the round.");

            tec.Round.Cancel(tec.UtcNow);
            await lifecycleService.RefundAllPlacedBetsAsync(tec.Round, ct);
        }
    }
}