using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Cqrs;
using BlackTeam.BLL.Services;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Enums;
using BlackTeam.DAL.Specifications;

namespace BlackTeam.BLL.Commands.StartRound;

public sealed record StartRoundCommand(Guid TableId) : ICommand<Guid>;

public sealed class StartRoundCommandHandler : ICommandHandler<StartRoundCommand, Guid>
{
    private readonly IUnitOfWork _uow;
    private readonly RoundLockService _lockService;
    private readonly ShoeService _shoeService;
    private readonly TableManager _tableManager;
    private readonly RoundOrchestrator _orchestrator;

    public StartRoundCommandHandler(
        IUnitOfWork uow,
        RoundLockService lockService,
        ShoeService shoeService,
        TableManager tableManager,
        RoundOrchestrator orchestrator)
    {
        _uow = uow;
        _lockService = lockService;
        _shoeService = shoeService;
        _tableManager = tableManager;
        _orchestrator = orchestrator;
    }

    public async Task<Guid> HandleAsync(StartRoundCommand command, CancellationToken ct = default)
    {
        await using var _ = await _lockService.AcquireTableLockAsync(command.TableId, ct);

        var seatedPlayers = await _tableManager.GetPlayersAsync(command.TableId, ct);
        if (seatedPlayers.Count < 2)
            throw new InvalidOperationException("At least 2 players are required at the table to start.");

        GameTable table;
        GameRound round;
        Shoe shoe;

        await _uow.BeginTransactionAsync(ct);
        try
        {
            table = await _uow.Tables.FirstOrDefaultAsync(new TableWithConfigurationSpec(command.TableId), ct)
                ?? throw new InvalidOperationException("Table not found.");

            var latestRound = await _uow.Rounds.FirstOrDefaultAsync(
                new LatestRoundByTableSpec(command.TableId), ct);

            if (latestRound is not null &&
                latestRound.Status is not (RoundStatus.Completed or RoundStatus.Cancelled))
            {
                throw new InvalidOperationException("Previous round is still in progress.");
            }

            shoe = await _shoeService.GetOrCreateShoeAsync(table, ct);

            var nextNumber = (latestRound?.RoundNumber ?? 0) + 1;
            round = new GameRound(table.Id, shoe.Id, nextNumber, table.Configuration);
            round.Start(); 

            await _uow.Rounds.AddAsync(round, ct);
            await _uow.CommitAsync(ct);
        }
        catch
        {
            await _uow.RollbackAsync(ct);
            throw;
        }

        await _orchestrator.CacheAndBroadcastAsync(table, round, shoe, ct);
        return round.Id;
    }
}