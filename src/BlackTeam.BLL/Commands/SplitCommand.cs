using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services;
using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Enums;
using MediatR;

namespace BlackTeam.BLL.Commands;

public sealed record SplitCommand(Guid TableId, Guid RoundId, Guid PlayerId, Guid HandId) : IRequest;

public sealed class SplitCommandHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    RoundLockService lockService,
    RoundOrchestrator orchestrator) : IRequestHandler<SplitCommand>
{
    public Task Handle(SplitCommand c, CancellationToken ct = default)
        => PlayerActionHelper.ExecuteAsync(uow, sessionStore, lockService, orchestrator,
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
