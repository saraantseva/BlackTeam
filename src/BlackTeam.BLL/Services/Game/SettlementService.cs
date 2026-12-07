using BlackTeam.BLL.Entities;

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
}