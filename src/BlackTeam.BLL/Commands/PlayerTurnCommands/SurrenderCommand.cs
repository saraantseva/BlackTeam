using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Services;
using MediatR;

namespace BlackTeam.BLL.Commands.PlayerTurnCommands;

public sealed record SurrenderCommand(
    Guid TableId, 
    Guid RoundId, 
    Guid PlayerId, 
    Guid HandId) : IPlayerTurnCommand;

public sealed class SurrenderCommandHandler(
    ITableExecutionContext tec) : IRequestHandler<SurrenderCommand>
{
    public Task Handle(SurrenderCommand c, CancellationToken ct = default)
    {
        tec.Round.Surrender(tec.UtcNow);
        return Task.CompletedTask;
    }
}
