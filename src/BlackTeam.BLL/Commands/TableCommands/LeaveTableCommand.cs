using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Queries;
using BlackTeam.BLL.Services.Game;
using BlackTeam.DAL.Abstractions;
using MediatR;

namespace BlackTeam.BLL.Commands.TableCommands;

public sealed record LeaveTableCommand(
    Guid TableId, 
    Guid PlayerId) : IRequest, ITableCommand;

public sealed class LeaveTableCommandHandler(
    TableLifecycleService tls) : IRequestHandler<LeaveTableCommand>
{
    public async Task Handle(LeaveTableCommand command, CancellationToken ct = default)
    {
        await tls.LeaveTableAsync(command.TableId, command.PlayerId, ct);
    }
}
