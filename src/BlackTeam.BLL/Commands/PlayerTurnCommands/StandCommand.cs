using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Services;
using MediatR;

namespace BlackTeam.BLL.Commands.PlayerTurnCommands;

public sealed record StandCommand(
    Guid TableId,
    Guid RoundId,
    Guid PlayerId,
    Guid HandId) : IRequest;

public sealed class StandCommandHandler(
    ITableRoundRunner roundRunner) : IRequestHandler<StandCommand>
{
    public Task Handle(StandCommand c, CancellationToken ct = default)
        => roundRunner.ExecutePlayerTurnAsync(c.TableId, c.RoundId, c.PlayerId, c.HandId, (ctx, _) =>
        {
            ctx.Round.Stand(ctx.UtcNow);
            return Task.CompletedTask;
        }, ct);
}