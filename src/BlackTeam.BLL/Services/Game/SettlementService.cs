using BlackTeam.BLL.Entities;
using BlackTeam.DAL.Abstractions;

namespace BlackTeam.BLL.Services.Game;

public sealed class SettlementService
{
    private readonly IUnitOfWork _uow;

    public SettlementService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task PayOutAsync(GameRound round, CancellationToken ct = default)
    {
        var payoutsByPlayer = round.Hands
            .SelectMany(h => h.Bets)
            .Where(b => (b.Payout ?? 0m) > 0m)
            .GroupBy(b => b.PlayerId)
            .Select(g => new { PlayerId = g.Key, TotalPayout = g.Sum(b => b.Payout!.Value) });

        foreach (var item in payoutsByPlayer)
        {
            var player = await _uow.Players.GetByIdAsync(item.PlayerId, ct);
            player?.AddPayout(item.TotalPayout);
        }
    }
}