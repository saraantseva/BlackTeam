using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Enums;
using BlackTeam.BLL.Services.Game;
using MediatR;

namespace BlackTeam.BLL.Commands.PlayerTurnCommands;

public sealed record SplitCommand(
    Guid TableId,
    Guid RoundId,
    Guid PlayerId,
    Guid HandId) : IPlayerTurnCommand;

public sealed class SplitCommandHandler(
    PlayerWalletService walletService,
    ITableExecutionContext tec) : IRequestHandler<SplitCommand>
{
    public async Task Handle(SplitCommand c, CancellationToken ct = default)
    {
        var mainBet = tec.Round.ActiveHand!.Bets.First(b => b.Type == BetType.Main);

        tec.Round.Split(tec.DrawCard, tec.UtcNow);
        await walletService.DeductBetAsync(c.PlayerId, mainBet.Amount, ct);
    }
}