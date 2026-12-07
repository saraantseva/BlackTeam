using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Services;
using MediatR;

namespace BlackTeam.BLL.Commands.PlayerTurnCommands;

public sealed record HitCommand(Guid TableId, Guid RoundId, Guid PlayerId, Guid HandId) : IRequest;

public sealed class HitCommandHandler(
    ITableRoundRunner roundRunner) : IRequestHandler<HitCommand>
{
    public Task Handle(HitCommand c, CancellationToken ct = default)
        => roundRunner.ExecutePlayerTurnAsync(c.TableId, c.RoundId, c.PlayerId, c.HandId, (ctx, _) =>
        {
            ctx.Round.Hit(ctx.DrawCard, ctx.UtcNow);
            return Task.CompletedTask;
        }, ct);
}