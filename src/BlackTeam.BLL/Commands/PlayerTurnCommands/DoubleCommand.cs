using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Enums;
using BlackTeam.BLL.Services.Game;
using MediatR;

namespace BlackTeam.BLL.Commands.PlayerTurnCommands;

public sealed record DoubleCommand(
    Guid TableId,
    Guid RoundId,
    Guid PlayerId,
    Guid HandId) : IRequest;

public sealed class DoubleCommandHandler(
    ITableRoundRunner roundRunner,
    PlayerWalletService walletService) : IRequestHandler<DoubleCommand>
{
    public Task Handle(DoubleCommand c, CancellationToken ct = default)
        => roundRunner.ExecutePlayerTurnAsync(c.TableId, c.RoundId, c.PlayerId, c.HandId, async (ctx, token) =>
        {
            var mainBet = ctx.Round.ActiveHand!.Bets.First(b => b.Type == BetType.Main);

            ctx.Round.Double(ctx.DrawCard, ctx.UtcNow);
            await walletService.DeductBetAsync(c.PlayerId, mainBet.Amount, token);
        }, ct);
}