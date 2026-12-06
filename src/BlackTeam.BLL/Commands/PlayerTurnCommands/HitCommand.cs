using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Services;
using MediatR;

namespace BlackTeam.BLL.Commands.PlayerTurnCommands;

public sealed record HitCommand(Guid TableId, Guid RoundId, Guid PlayerId, Guid HandId) : IPlayerTurnCommand;

public sealed class HitCommandHandler(
    ITableExecutionContext tec) : IRequestHandler<HitCommand>
{
    public Task Handle(HitCommand c, CancellationToken ct = default)
    { 
        tec.Round.Hit(tec.Shoe.Draw, tec.UtcNow);
        return Task.CompletedTask;
    }
}
