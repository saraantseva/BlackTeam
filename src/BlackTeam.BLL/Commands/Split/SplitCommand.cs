using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Cqrs;
using BlackTeam.BLL.Services;
using BlackTeam.DAL.Enums;

namespace BlackTeam.BLL.Commands.Split;

public sealed record SplitCommand(Guid TableId, Guid RoundId, Guid PlayerId, Guid HandId) : ICommand;

public sealed class SplitCommandHandler(
    IUnitOfWork uow,
    RoundLockService lockService,
    RoundOrchestrator orchestrator) : ICommandHandler<SplitCommand>
{
    public Task HandleAsync(SplitCommand c, CancellationToken ct = default)
        => PlayerActionHelper.ExecuteAsync(uow, lockService, orchestrator,
            c.TableId, c.RoundId, c.PlayerId, c.HandId,
            async (round, shoe) =>
            {
                var mainBet = round.ActiveHand!.Bets.First(b => b.Type == BetType.Main);
                var player = await uow.Players.GetByIdAsync(c.PlayerId, ct)
                    ?? throw new InvalidOperationException("Player not found.");

                player.DeductBet(mainBet.Amount);
                round.Split(shoe.Draw);
            }, ct);
}