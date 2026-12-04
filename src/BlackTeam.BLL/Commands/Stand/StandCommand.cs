using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Cqrs;
using BlackTeam.BLL.Services;

namespace BlackTeam.BLL.Commands.Stand;

public sealed record StandCommand(Guid TableId, Guid RoundId, Guid PlayerId, Guid HandId) : ICommand;

public sealed class StandCommandHandler(
    IUnitOfWork uow,
    RoundLockService lockService,
    RoundOrchestrator orchestrator) : ICommandHandler<StandCommand>
{
    public Task HandleAsync(StandCommand c, CancellationToken ct = default)
        => PlayerActionHelper.ExecuteAsync(uow, lockService, orchestrator,
            c.TableId, c.RoundId, c.PlayerId, c.HandId,
            (round, _) => { round.Stand(); return Task.CompletedTask; }, ct);
}