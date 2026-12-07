using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services.Game;
using MediatR;

namespace BlackTeam.BLL.Commands.TableRoundCommands
{
    public sealed record CancelRoundCommand(
        Guid TableId,
        Guid RoundId,
        Guid CallerPlayerId) : IRequest;

    public sealed class CancelRoundCommandHandler(
        ITableRoundRunner roundRunner,
        SettlementService settlement) : IRequestHandler<CancelRoundCommand>
    {
        public Task Handle(CancelRoundCommand command, CancellationToken ct = default)
            => roundRunner.ExecuteRoundActionAsync(command.TableId, command.RoundId, async (ctx, token) =>
            {
                var host = ctx.Session.GetActiveHostSeat();
                if (host is null || host.PlayerId != command.CallerPlayerId)
                    throw new InvalidOperationException("Only the table host can cancel the round.");

                ctx.Round.Cancel(ctx.UtcNow);
                await settlement.RefundAllPlacedBetsAsync(ctx.Round, token);
            }, ct);
    }
}