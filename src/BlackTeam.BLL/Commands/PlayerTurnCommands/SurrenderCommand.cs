using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Services;
using MediatR;

namespace BlackTeam.BLL.Commands.PlayerTurnCommands;

public sealed record SurrenderCommand(
    Guid TableId,
    Guid RoundId,
    Guid PlayerId,
    Guid HandId) : IRequest;

public sealed class SurrenderCommandHandler(
    ITableRoundRunner roundRunner) : IRequestHandler<SurrenderCommand>
{
    public Task Handle(SurrenderCommand c, CancellationToken ct = default)
        => roundRunner.ExecutePlayerTurnAsync(c.TableId, c.RoundId, c.PlayerId, c.HandId, (ctx, _) =>
        {
            ctx.Round.Surrender(ctx.UtcNow);
            return Task.CompletedTask;
        }, ct);
}