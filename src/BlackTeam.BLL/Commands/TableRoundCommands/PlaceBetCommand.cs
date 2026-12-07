using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Enums;
using BlackTeam.BLL.Services.Game;
using MediatR;

namespace BlackTeam.BLL.Commands.TableRoundCommands;

public sealed record PlaceBetCommand(
    Guid TableId,
    Guid RoundId,
    Guid PlayerId,
    decimal Amount) : IRequest;

public sealed class PlaceBetCommandHandler(
    ITableRoundRunner roundRunner,
    PlayerWalletService walletService) : IRequestHandler<PlaceBetCommand>
{
    public Task Handle(PlaceBetCommand command, CancellationToken ct = default)
        => roundRunner.ExecuteRoundActionAsync(command.TableId, command.RoundId, async (ctx, token) =>
        {
            var seats = ctx.Session.GetSeatsSnapshot();
            var seat = seats.FirstOrDefault(s => s.PlayerId == command.PlayerId)
                ?? throw new InvalidOperationException("Player is not seated at this table.");

            ctx.Round.PlaceBet(command.PlayerId, seat.SeatIndex, command.Amount, ctx.UtcNow);
            await walletService.DeductBetAsync(command.PlayerId, command.Amount, token);

            if (seat.Status == SeatStatus.Disconnected)
            {
                ctx.Session.MarkSeatActive(command.PlayerId);
                seats = ctx.Session.GetSeatsSnapshot();
            }

            var activePlayerIds = seats
                .Where(s => s.Status == SeatStatus.Active)
                .Select(s => s.PlayerId)
                .ToHashSet();

            var betPlayerIds = ctx.Round.Hands
                .Select(h => h.PlayerId)
                .ToHashSet();

            if (activePlayerIds.Count >= 2 && activePlayerIds.All(betPlayerIds.Contains))
            {
                ctx.Round.CloseBetting(ctx.UtcNow);
                ctx.Round.DealInitialCards(ctx.DrawCard, ctx.UtcNow);
            }
        }, ct);
}