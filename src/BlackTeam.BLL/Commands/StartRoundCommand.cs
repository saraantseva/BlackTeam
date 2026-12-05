using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services;
using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Enums2;
using BlackTeam.DAL.Specifications;
using MediatR;

namespace BlackTeam.BLL.Commands;

public sealed record StartRoundCommand(Guid TableId) : IRequest<Guid>;

public sealed class StartRoundCommandHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    RoundLockService lockService,
    ShoeService shoeService,
    TableManager tableManager,
    RoundOrchestrator orchestrator) : IRequestHandler<StartRoundCommand, Guid>
{
    public async Task<Guid> Handle(StartRoundCommand command, CancellationToken ct = default)
    {
        await using var _ = await lockService.AcquireTableLockAsync(command.TableId, ct);

        var seats = tableManager.GetSeats(command.TableId);
        if (seats.Count(s => s.Status == SeatStatus.Active) < 2)
            throw new InvalidOperationException("At least 2 players are required at the table to start.");

        var table = await uow.Tables.FirstOrDefaultAsync(
            new TableWithConfigurationSpec(command.TableId, asNoTracking: true), ct)
            ?? throw new InvalidOperationException("Table not found.");

        var session = sessionStore.GetOrCreate(command.TableId);

        if (session.CurrentRound is not null &&
            session.CurrentRound.Status is not (RoundStatus.Completed or RoundStatus.Cancelled))
        {
            throw new InvalidOperationException("Previous round is still in progress.");
        }

        var shoe = shoeService.GetOrCreateShoe(session, table);
        session.LastRoundNumber++;

        var round = new GameRound(table.Id, shoe.Id, session.LastRoundNumber, table.Configuration);
        round.Start();
        session.CurrentRound = round;

        await orchestrator.CacheAndBroadcastAsync(table, round, shoe, ct);
        return round.Id;
    }
}
