using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;
using BlackTeam.BLL.Queries;
using BlackTeam.BLL.Services.Session;
using BlackTeam.Contracts.Dtos;
using MediatR;

namespace BlackTeam.BLL.Services.Game
{
    public sealed class RoundOrchestrator(
        IClock clock,
        ShoeService shoeService,
        SettlementService settlement,
        ITableStateBuilder stateBuilder,
        IRealtimeNotifier notifier,
        ISender sender)
    {
        public async Task CompleteDealerTurnIfNeededAsync(
            TableSession session,
            TableInfo? table,
            GameRound round,
            CancellationToken ct = default)
        {
            if (round.Status == RoundStatus.DealerTurn)
            {
                Func<Card> draw = table is not null
                    ? () => shoeService.DrawCard(session, table)
                    : () => (session.CurrentShoe ?? throw new InvalidOperationException("Shoe not found.")).Draw();

                round.PlayDealer(draw, clock.UtcNow);
                round.Settle(clock.UtcNow);
                await settlement.PayOutAsync(round, ct);
                session.RecordCompletedRound(round);
            }
        }

        public async Task<TableStateDto> BroadcastStateAsync(
            TableInfo table,
            GameRound? round,
            Shoe? shoe,
            CancellationToken ct = default)
        {
            var dto = await stateBuilder.BuildAsync(table, round, shoe, ct);
            await notifier.BroadcastTableStateAsync(table.Id, dto, ct);
            return dto;
        }

        public async Task BroadcastLobbyAsync(CancellationToken ct = default)
        {
            var lobby = await sender.Send(new GetLobbyQuery(), ct);
            await notifier.BroadcastLobbyAsync(lobby, ct);
        }
    }
}