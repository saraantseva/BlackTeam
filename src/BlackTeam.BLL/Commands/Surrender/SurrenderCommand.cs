using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Cqrs;
using BlackTeam.BLL.Services;

namespace BlackTeam.BLL.Commands.Surrender;

public sealed record SurrenderCommand(Guid TableId, Guid RoundId, Guid PlayerId, Guid HandId) : ICommand;

public sealed class SurrenderCommandHandler(
    IUnitOfWork uow,
    RoundLockService lockService,
    RoundOrchestrator orchestrator) : ICommandHandler<SurrenderCommand>
{
    public Task HandleAsync(SurrenderCommand c, CancellationToken ct = default)
        => PlayerActionHelper.ExecuteAsync(uow, lockService, orchestrator,
            c.TableId, c.RoundId, c.PlayerId, c.HandId,
            (round, _) => { round.Surrender(); return Task.CompletedTask; }, ct);
}