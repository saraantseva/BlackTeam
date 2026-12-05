using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services;
using MediatR;

namespace BlackTeam.BLL.Commands;

public sealed record HitCommand(Guid TableId, Guid RoundId, Guid PlayerId, Guid HandId) : IRequest;

public sealed class HitCommandHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    RoundLockService lockService,
    RoundOrchestrator orchestrator) : IRequestHandler<HitCommand>
{
    public Task Handle(HitCommand c, CancellationToken ct = default)
        => PlayerActionHelper.ExecuteAsync(uow, sessionStore, lockService, orchestrator,
            c.TableId, c.RoundId, c.PlayerId, c.HandId,
            (round, shoe) => { round.Hit(shoe.Draw); return Task.CompletedTask; }, ct);
}
