using BlackTeam.BLL.Entities;
using BlackTeam.BLL.Enums;

namespace BlackTeam.BLL.Services.Game;

public sealed class SettlementService(PlayerWalletService walletService)
{
    public async Task PayOutAsync(GameRound round, CancellationToken ct = default)
    {
        var payoutsByPlayer = round.Hands
            .SelectMany(h => h.Bets)
            .Where(b => (b.Payout ?? 0m) > 0m)
            .GroupBy(b => b.PlayerId)
            .ToDictionary(g => g.Key, g => g.Sum(b => b.Payout!.Value));

        await walletService.CreditPayoutsAsync(payoutsByPlayer, ct);
    }

    public async Task RefundAllPlacedBetsAsync(GameRound round, CancellationToken ct = default)
    {
        var placedBets = round.Hands
            .SelectMany(h => h.Bets)
            .Where(b => b.Status == BetStatus.Placed)
            .ToList();

        if (placedBets.Count == 0)
            return;

        var refundsByPlayer = placedBets
            .GroupBy(b => b.PlayerId)
            .ToDictionary(g => g.Key, g => g.Sum(b => b.Amount));

        await walletService.CreditPayoutsAsync(refundsByPlayer, ct);

        foreach (var bet in placedBets)
            bet.MarkRefunded();
    }

    public async Task RefundHandAsync(Hand hand, CancellationToken ct = default)
    {
        var placedBets = hand.Bets
            .Where(b => b.Status == BetStatus.Placed)
            .ToList();

        var refund = placedBets.Sum(b => b.Amount);
        if (refund <= 0m)
            return;

        await walletService.CreditPayoutAsync(hand.PlayerId, refund, ct);

        foreach (var bet in placedBets)
            bet.MarkRefunded();
    }
}