using BlackTeam.BLL.Abstractions.Commands;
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
        tec.Round.Surrender();
        return Task.CompletedTask;
    }
}
