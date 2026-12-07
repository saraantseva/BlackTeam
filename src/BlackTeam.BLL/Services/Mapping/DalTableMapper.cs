using BlackTeam.BLL.Entities;
using DalGameTable = BlackTeam.DAL.Entities.GameTable;
using DalTableConfiguration = BlackTeam.DAL.Entities.TableConfiguration;

namespace BlackTeam.BLL.Services.Mapping;

internal static class DalTableMapper
{
    public static TableRules ToDomain(this DalTableConfiguration config) => new(
        id: config.Id,
        name: config.Name,
        deckCount: config.DeckCount,
        minBet: config.MinBet,
        maxBet: config.MaxBet,
        blackjackPayout: config.BlackjackPayout,
        insurancePayout: config.InsurancePayout,
        dealerHitsSoft17: config.DealerHitsSoft17,
        allowSurrender: config.AllowSurrender,
        allowDoubleAfterSplit: config.AllowDoubleAfterSplit,
        maxSplits: config.MaxSplits);

    public static TableInfo ToDomain(this DalGameTable table) => new(
        id: table.Id,
        name: table.Name,
        isActive: table.IsActive,
        rules: table.Configuration.ToDomain());
}