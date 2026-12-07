using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Enums;
using BlackTeam.BLL.Services.Game;
using MediatR;

namespace BlackTeam.BLL.Commands.PlayerTurnCommands;

public sealed record SplitCommand(
    Guid TableId,
    Guid RoundId,
    Guid PlayerId,
    Guid HandId) : IRequest;

public sealed class SplitCommandHandler(
    ITableRoundRunner roundRunner,
    PlayerWalletService walletService) : IRequestHandler<SplitCommand>
{
    public Task Handle(SplitCommand c, CancellationToken ct = default)
        => roundRunner.ExecutePlayerTurnAsync(c.TableId, c.RoundId, c.PlayerId, c.HandId, async (ctx, token) =>
        {
            var mainBet = ctx.Round.ActiveHand!.Bets.First(b => b.Type == BetType.Main);

            ctx.Round.Split(ctx.DrawCard, ctx.UtcNow);
            await walletService.DeductBetAsync(c.PlayerId, mainBet.Amount, token);
        }, ct);
}