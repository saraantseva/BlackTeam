using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Enums;
using BlackTeam.DAL.Abstractions;
using MediatR;

namespace BlackTeam.BLL.Commands.PlayerTurnCommands;

public sealed record DoubleCommand(
    Guid TableId, 
    Guid RoundId, 
    Guid PlayerId, 
    Guid HandId) : IPlayerTurnCommand;

public sealed class DoubleCommandHandler(
    IUnitOfWork uow,
    ITableExecutionContext tec) : IRequestHandler<DoubleCommand>
{
    public async Task Handle(DoubleCommand c, CancellationToken ct = default)
    {
        var mainBet = tec.Round.ActiveHand!.Bets.First(b => b.Type == BetType.Main);

        var player = await uow.Players.GetByIdAsync(c.PlayerId, ct)
            ?? throw new InvalidOperationException("Player not found.");

        player.DeductBet(mainBet.Amount);
        tec.Round.Double(tec.Shoe.Draw, tec.UtcNow);
    }
}
