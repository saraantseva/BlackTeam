using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Enums;
using Microsoft.EntityFrameworkCore;

namespace BlackTeam.DAL.Persistence.Seed;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(BlackjackDbContext db, CancellationToken ct = default)
    {
        if (await db.TableConfigurations.AnyAsync(ct))
            return;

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

        var shoe1 = new Shoe(table1.Id, classicConfig.DeckCount, Random.Shared.Next());
        var shoe2 = new Shoe(table2.Id, vipConfig.DeckCount, Random.Shared.Next());

        var player1 = new Player("Alice", "alice@blackteam.local", 5000m);
        var player2 = new Player("Bob", "bob@blackteam.local", 5000m);

        await db.TableConfigurations.AddRangeAsync([classicConfig, vipConfig], ct);
        await db.GameTables.AddRangeAsync([table1, table2], ct);
        await db.Shoes.AddRangeAsync([shoe1, shoe2], ct);
        await db.Players.AddRangeAsync([player1, player2], ct);

        await db.SaveChangesAsync(ct);
    }
}