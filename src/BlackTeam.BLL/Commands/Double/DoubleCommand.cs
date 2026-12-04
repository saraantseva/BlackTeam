using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Cqrs;
using BlackTeam.BLL.Services;
using BlackTeam.DAL.Enums;

namespace BlackTeam.BLL.Commands.Double;

public sealed record DoubleCommand(Guid TableId, Guid RoundId, Guid PlayerId, Guid HandId) : ICommand;

public sealed class DoubleCommandHandler(
    IUnitOfWork uow,
    RoundLockService lockService,
    RoundOrchestrator orchestrator) : ICommandHandler<DoubleCommand>
{
    public Task HandleAsync(DoubleCommand c, CancellationToken ct = default)
        => PlayerActionHelper.ExecuteAsync(uow, lockService, orchestrator,
            c.TableId, c.RoundId, c.PlayerId, c.HandId,
            async (round, shoe) =>
            {
                var mainBet = round.ActiveHand!.Bets.First(b => b.Type == BetType.Main);
                var player = await uow.Players.GetByIdAsync(c.PlayerId, ct)
                    ?? throw new InvalidOperationException("Player not found.");

                player.DeductBet(mainBet.Amount);
                round.Double(shoe.Draw);
            }, ct);
}