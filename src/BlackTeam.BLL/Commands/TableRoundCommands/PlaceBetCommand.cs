using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Enums;
using BlackTeam.BLL.Services.Game;
using MediatR;

namespace BlackTeam.BLL.Commands.TableRoundCommands;

public sealed record PlaceBetCommand(
    Guid TableId,
    Guid RoundId,
    Guid PlayerId,
    decimal Amount) : ITableRoundCommand;

public sealed class PlaceBetCommandHandler(
    PlayerWalletService walletService,
    ITableExecutionContext tec) : IRequestHandler<PlaceBetCommand>
{
    public async Task Handle(PlaceBetCommand command, CancellationToken ct = default)
    {
        var seats = tec.Session.GetSeatsSnapshot();
        var seat = seats.FirstOrDefault(s => s.PlayerId == command.PlayerId)
            ?? throw new InvalidOperationException("Player is not seated at this table.");

        tec.Round.PlaceBet(command.PlayerId, seat.SeatIndex, command.Amount, tec.UtcNow);
        await walletService.DeductBetAsync(command.PlayerId, command.Amount, ct);

        if (seat.Status == SeatStatus.Disconnected)
        {
            tec.Session.MarkSeatActive(command.PlayerId);
            seats = tec.Session.GetSeatsSnapshot();
        }

        var activePlayerIds = seats
            .Where(s => s.Status == SeatStatus.Active)
            .Select(s => s.PlayerId)
            .ToHashSet();

        var betPlayerIds = tec.Round.Hands
            .Select(h => h.PlayerId)
            .ToHashSet();

        if (activePlayerIds.Count >= 2 && activePlayerIds.All(betPlayerIds.Contains))
        {
            tec.Round.CloseBetting(tec.UtcNow);
            tec.Round.DealInitialCards(tec.DrawCard, tec.UtcNow);
        }
    }
}