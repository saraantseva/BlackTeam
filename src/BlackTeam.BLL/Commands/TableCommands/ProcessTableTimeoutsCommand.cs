using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Services.Game;
using MediatR;

namespace BlackTeam.BLL.Commands.TableCommands;

public sealed record ProcessTableTimeoutsCommand(Guid TableId) : IRequest, ITableCommand;

public sealed class ProcessTableTimeoutsCommandHandler(
    TableTimeoutService timeoutService) : IRequestHandler<ProcessTableTimeoutsCommand>
{
    public Task Handle(ProcessTableTimeoutsCommand command, CancellationToken ct = default)
        => timeoutService.ProcessTimeoutsAsync(command.TableId, ct);
}