using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services;
using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Enums2;
using BlackTeam.DAL.Specifications;
using MediatR;

namespace BlackTeam.BLL.Commands;

public sealed record PlaceBetCommand(
    Guid TableId,
    Guid RoundId,
    Guid PlayerId,
    int SeatIndex,
    decimal Amount) : IRequest;

public sealed class PlaceBetCommandHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    RoundLockService lockService,
    ShoeService shoeService,
    RoundOrchestrator orchestrator) : IRequestHandler<PlaceBetCommand>
{
    public async Task Handle(PlaceBetCommand command, CancellationToken ct = default)
    {
        await using var _ = await lockService.AcquireTableLockAsync(command.TableId, ct);

        var table = await uow.Tables.FirstOrDefaultAsync(
            new TableWithConfigurationSpec(command.TableId, asNoTracking: true), ct)
            ?? throw new InvalidOperationException("Table not found.");

        var session = sessionStore.Get(command.TableId)
            ?? throw new InvalidOperationException("Table session not found.");

        var seat = session.Seats.FirstOrDefault(s => s.PlayerId == command.PlayerId)
            ?? throw new InvalidOperationException("Player is not seated at this table.");

        var round = session.CurrentRound;
        if (round is null || round.Id != command.RoundId)
            throw new InvalidOperationException("Round not found.");

        var shoe = shoeService.GetOrCreateShoe(session, table);

        await uow.BeginTransactionAsync(ct);
        try
        {
            var player = await uow.Players.GetByIdAsync(command.PlayerId, ct)
                ?? throw new InvalidOperationException("Player not found.");

            player.DeductBet(command.Amount);
            round.PlaceBet(command.PlayerId, seat.SeatIndex, command.Amount);

            if (seat.Status == SeatStatus.Disconnected)
                seat.MarkActive();

            // Если все активные игроки за столом сделали ставки — сразу раздаём карты
            var activePlayerIds = session.Seats
                .Where(s => s.Status == SeatStatus.Active)
                .Select(s => s.PlayerId)
                .ToHashSet();

            var betPlayerIds = round.Hands
                .Select(h => h.PlayerId)
                .ToHashSet();

            if (activePlayerIds.Count >= 2 && activePlayerIds.All(betPlayerIds.Contains))
            {
                round.CloseBetting();
                round.DealInitialCards(shoe.Draw);
                await orchestrator.CompleteDealerTurnIfNeededAsync(session, round, shoe, ct);
            }

            await uow.CommitAsync(ct);
        }
        catch
        {
            await uow.RollbackAsync(ct);
            throw;
        }

        await orchestrator.CacheAndBroadcastAsync(table, round, shoe, ct);
    }
}
