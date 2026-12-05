using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Enums;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace BlackTeam.DAL.Persistence.Seed;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(BlackjackDbContext db, CancellationToken ct = default)
    {
        if (!await db.TableConfigurations.AnyAsync(ct))
        {
            var classicConfig = new TableConfiguration(
                name: "Classic 6-Deck",
                variant: GameVariant.American,
                deckCount: 6,
                minBet: 10m,
                maxBet: 1000m,
                blackjackPayout: 1.5m,
                insurancePayout: 2m,
                dealerHitsSoft17: false,
                allowSurrender: true,
                allowDoubleAfterSplit: true,
                maxSplits: 3);

            var vipConfig = new TableConfiguration(
                name: "VIP High Roller",
                variant: GameVariant.American,
                deckCount: 8,
                minBet: 100m,
                maxBet: 10000m,
                blackjackPayout: 1.5m,
                insurancePayout: 2m,
                dealerHitsSoft17: true,
                allowSurrender: true,
                allowDoubleAfterSplit: true,
                maxSplits: 3);

            var table1 = new GameTable("Table #1 (Classic)", classicConfig);
            var table2 = new GameTable("Table #2 (VIP)", vipConfig);

            await db.TableConfigurations.AddRangeAsync([classicConfig, vipConfig], ct);
            await db.GameTables.AddRangeAsync([table1, table2], ct);
        }

        if (!await db.Players.AnyAsync(ct))
        {
            var defaultHash = HashDemoPassword("123456");
            var player1 = new Player("Shavlick", "shavlick@blackteam.local", defaultHash, 5000m);
            var player2 = new Player("Markov", "markov@blackteam.local", defaultHash, 5000m);
            await db.Players.AddRangeAsync([player1, player2], ct);
        }

        await db.SaveChangesAsync(ct);
    }

    private static string HashDemoPassword(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }
}
