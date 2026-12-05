using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services;
using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Enums;
using MediatR;

namespace BlackTeam.BLL.Commands;

public sealed record DoubleCommand(Guid TableId, Guid RoundId, Guid PlayerId, Guid HandId) : IRequest;

public sealed class DoubleCommandHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    RoundLockService lockService,
    RoundOrchestrator orchestrator) : IRequestHandler<DoubleCommand>
{
    public Task Handle(DoubleCommand c, CancellationToken ct = default)
        => PlayerActionHelper.ExecuteAsync(uow, sessionStore, lockService, orchestrator,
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
