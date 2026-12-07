using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;
using BlackTeam.BLL.Services.Game;
using BlackTeam.BLL.Services.Session;

public sealed class RoundOrchestrator(
    IClock clock,
    ShoeService shoeService,
    SettlementService settlement)
{
    public async Task CompleteDealerTurnIfNeededAsync(
        TableSession session,
        TableInfo? table,
        GameRound round,
        CancellationToken ct = default)
    {
        if (round.Status != RoundStatus.DealerTurn)
            return;

        Func<Card> draw = table is not null
            ? () => shoeService.DrawCard(session, table)
            : () => (session.CurrentShoe ?? throw new InvalidOperationException("Shoe not found.")).Draw();

        round.PlayDealer(draw, clock.UtcNow);
        round.Settle(clock.UtcNow);
        await settlement.PayOutAsync(round, ct);
        session.RecordCompletedRound(round);
    }
}