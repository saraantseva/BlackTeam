using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Enums;
using BlackTeam.BLL.Queries;
using BlackTeam.BLL.Services.Game;
using BlackTeam.Contracts;
using BlackTeam.DAL.Abstractions;
using MediatR;

namespace BlackTeam.BLL.Commands.TableCommands;

public sealed record ProcessTableTimeoutsCommand(Guid TableId) : IRequest, ITableCommand;

public sealed class ProcessTableTimeoutsCommandHandler(
    TableLifecycleService tls) : IRequestHandler<ProcessTableTimeoutsCommand>
{
    public async Task Handle(ProcessTableTimeoutsCommand command, CancellationToken ct = default)
    {
        await tls.ProcessTimeoutsAsync(command.TableId, ct);
    }
}
