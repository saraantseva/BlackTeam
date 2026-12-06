using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;
using BlackTeam.BLL.Services.Game;
using BlackTeam.DAL.Abstractions;
using MediatR;

namespace BlackTeam.BLL.Commands.TableCommands;

public sealed record StartRoundCommand(Guid TableId) : IRequest<Guid>, ITableCommand;

public sealed class StartRoundCommandHandler(
    IClock clock,
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    TableManager tableManager,
    ShoeService shoeService,
    RoundOrchestrator orchestrator) : IRequestHandler<StartRoundCommand, Guid>
{
    public async Task<Guid> Handle(StartRoundCommand command, CancellationToken ct = default)
    {
        var seats = tableManager.GetSeats(command.TableId);
        if (seats.Count(s => s.Status == SeatStatus.Active) < 2)
            throw new InvalidOperationException("At least 2 players are required at the table to start.");

        var table = await uow.Tables.GetWithConfigurationAsync(command.TableId, ct)
            ?? throw new InvalidOperationException("Table not found.");

        var session = sessionStore.GetOrCreate(command.TableId);

        if (session.CurrentRound is not null &&
            session.CurrentRound.Status is not (RoundStatus.Completed or RoundStatus.Cancelled))
        {
            throw new InvalidOperationException("Previous round is still in progress.");
        }

        var shoe = shoeService.GetOrCreateShoe(session, table);
        session.LastRoundNumber++;

        var round = new GameRound(table.Id, shoe.Id, session.LastRoundNumber, 
            table.Configuration, clock.UtcNow);
        round.Start(clock.UtcNow);
        session.CurrentRound = round;

        await orchestrator.BroadcastStateAsync(table, round, shoe, ct);
        return round.Id;
    }
}
