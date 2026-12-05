using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services;
using MediatR;

namespace BlackTeam.BLL.Commands;

public sealed record SurrenderCommand(Guid TableId, Guid RoundId, Guid PlayerId, Guid HandId) : IRequest;

public sealed class SurrenderCommandHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    RoundLockService lockService,
    RoundOrchestrator orchestrator) : IRequestHandler<SurrenderCommand>
{
    public Task Handle(SurrenderCommand c, CancellationToken ct = default)
        => PlayerActionHelper.ExecuteAsync(uow, sessionStore, lockService, orchestrator,
            c.TableId, c.RoundId, c.PlayerId, c.HandId,
            (round, _) => { round.Surrender(); return Task.CompletedTask; }, ct);
}
