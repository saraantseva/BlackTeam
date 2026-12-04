using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Cqrs;
using BlackTeam.BLL.Services;
using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Specifications;

namespace BlackTeam.BLL.Queries.GetLobby;

public sealed record GetLobbyQuery : IQuery<IReadOnlyList<LobbyTableDto>>;

public sealed class GetLobbyQueryHandler(
    IUnitOfWork uow,
    TableManager tableManager) : IQueryHandler<GetLobbyQuery, IReadOnlyList<LobbyTableDto>>
{
    public async Task<IReadOnlyList<LobbyTableDto>> HandleAsync(GetLobbyQuery query, CancellationToken ct = default)
    {
        var tables = await uow.Tables.ListAsync(new ActiveTablesSpec(), ct);
        var result = new List<LobbyTableDto>(tables.Count);

        foreach (var t in tables)
        {
            var latestRound = await uow.Rounds.FirstOrDefaultAsync(
                new LatestRoundByTableSpec(t.Id, asNoTracking: true), ct);

            var seated = await tableManager.GetPlayersAsync(t.Id, ct);

            result.Add(new LobbyTableDto(
                Id: t.Id,
                Name: t.Name,
                Variant: t.Configuration.Variant.ToString(),
                MinBet: t.Configuration.MinBet,
                MaxBet: t.Configuration.MaxBet,
                DeckCount: t.Configuration.DeckCount,
                DealerHitsSoft17: t.Configuration.DealerHitsSoft17,
                AllowSurrender: t.Configuration.AllowSurrender,
                AllowDoubleAfterSplit: t.Configuration.AllowDoubleAfterSplit,
                MaxSplits: t.Configuration.MaxSplits,
                IsActive: t.IsActive,
                CurrentRoundStatus: latestRound?.Status.ToString(),
                PlayersCount: seated.Count));
        }

        return result;
    }
}