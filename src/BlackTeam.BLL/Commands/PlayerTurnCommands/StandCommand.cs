using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Services;
using MediatR;

namespace BlackTeam.BLL.Commands.PlayerTurnCommands;

public sealed record StandCommand(
    Guid TableId, 
    Guid RoundId, 
    Guid PlayerId, 
    Guid HandId) : IPlayerTurnCommand;

public sealed class StandCommandHandler(
    ITableExecutionContext tec) : IRequestHandler<StandCommand>
{
    public Task Handle(StandCommand c, CancellationToken ct = default)
    {
        tec.Round.Stand(tec.UtcNow);
        return Task.CompletedTask;
    }

}
