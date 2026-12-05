using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services;
using MediatR;

namespace BlackTeam.BLL.Commands;

public sealed record StandCommand(Guid TableId, Guid RoundId, Guid PlayerId, Guid HandId) : IRequest;

public sealed class StandCommandHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    RoundLockService lockService,
    RoundOrchestrator orchestrator) : IRequestHandler<StandCommand>
{
    public Task Handle(StandCommand c, CancellationToken ct = default)
        => PlayerActionHelper.ExecuteAsync(uow, sessionStore, lockService, orchestrator,
            c.TableId, c.RoundId, c.PlayerId, c.HandId,
            (round, _) => { round.Stand(); return Task.CompletedTask; }, ct);
}
