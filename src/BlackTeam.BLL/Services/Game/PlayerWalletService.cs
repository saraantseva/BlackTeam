using BlackTeam.BLL.Entities;
using BlackTeam.DAL.Abstractions;

namespace BlackTeam.BLL.Services.Game;

public sealed class PlayerWalletService(IUnitOfWork uow)
{
    public async Task DeductBetAsync(Guid playerId, decimal amount, CancellationToken ct = default)
    {
        var player = await uow.Players.GetForUpdateAsync(playerId, ct)
            ?? throw new InvalidOperationException("Player not found.");

        var updated = new PlayerWallet(player.Bankroll).DeductBet(amount);
        player.Bankroll = updated.Balance;
    }

    public async Task CreditPayoutAsync(Guid playerId, decimal amount, CancellationToken ct = default)
    {
        if (amount == 0m)
            return;

        var player = await uow.Players.GetForUpdateAsync(playerId, ct)
            ?? throw new InvalidOperationException("Player not found.");

        var updated = new PlayerWallet(player.Bankroll).AddPayout(amount);
        player.Bankroll = updated.Balance;
    }

    public async Task CreditPayoutsAsync(
        IReadOnlyDictionary<Guid, decimal> payoutsByPlayer,
        CancellationToken ct = default)
    {
        if (payoutsByPlayer.Count == 0)
            return;

        var players = await uow.Players.GetForUpdateAsync((IReadOnlyCollection<Guid>)payoutsByPlayer.Keys, ct);
        foreach (var player in players)
        {
            if (payoutsByPlayer.TryGetValue(player.Id, out var amount) && amount > 0m)
            {
                var updated = new PlayerWallet(player.Bankroll).AddPayout(amount);
                player.Bankroll = updated.Balance;
            }
        }
    }
}