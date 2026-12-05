using BlackTeam.BLL.Abstractions.Messaging;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;
using BlackTeam.BLL.Services.Session;
using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Entities;

namespace BlackTeam.BLL.Services.Game
{
    public sealed class RoundOrchestrator(
        SettlementService settlement,
        ITableStateBuilder stateBuilder,
        IRealtimeNotifier notifier)
    {
        public async Task CompleteDealerTurnIfNeededAsync(
            TableSession session,
            GameRound round,
            Shoe shoe,
            CancellationToken ct = default)
        {
            if (round.Status == RoundStatus.DealerTurn)
            {
                round.PlayDealer(shoe.Draw);
                round.Settle();
                await settlement.PayOutAsync(round, ct);
                session.RecordCompletedRound(round);
            }
        }

        public async Task<TableStateDto> BroadcastStateAsync(
            GameTable table,
            GameRound? round,
            Shoe? shoe,
            CancellationToken ct = default)
        {
            var dto = await stateBuilder.BuildAsync(table, round, shoe, ct);
            await notifier.BroadcastTableStateAsync(table.Id, dto, ct);
            return dto;
        }
    }
}