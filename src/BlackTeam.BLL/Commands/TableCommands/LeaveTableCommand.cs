using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Services.Game;
using MediatR;

namespace BlackTeam.BLL.Commands.TableCommands;

public sealed record LeaveTableCommand(
    Guid TableId,
    Guid PlayerId) : IRequest, ITableCommand;

public sealed class LeaveTableCommandHandler(
    TablePresenceService presenceService) : IRequestHandler<LeaveTableCommand>
{
    public Task Handle(LeaveTableCommand command, CancellationToken ct = default)
        => presenceService.LeaveTableAsync(command.TableId, command.PlayerId, ct);
}