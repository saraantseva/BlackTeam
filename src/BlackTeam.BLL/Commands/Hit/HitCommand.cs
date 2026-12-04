using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Cqrs;
using BlackTeam.BLL.Services;

namespace BlackTeam.BLL.Commands.Hit;

public sealed record HitCommand(Guid TableId, Guid RoundId, Guid PlayerId, Guid HandId) : ICommand;

public sealed class HitCommandHandler(
    IUnitOfWork uow,
    RoundLockService lockService,
    RoundOrchestrator orchestrator) : ICommandHandler<HitCommand>
{
    public Task HandleAsync(HitCommand c, CancellationToken ct = default)
        => PlayerActionHelper.ExecuteAsync(uow, lockService, orchestrator,
            c.TableId, c.RoundId, c.PlayerId, c.HandId,
            (round, shoe) => { round.Hit(shoe.Draw); return Task.CompletedTask; }, ct);
}