using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services;
using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Specifications;
using MediatR;

namespace BlackTeam.BLL.Queries;

public sealed record GetLobbyQuery : IRequest<IReadOnlyList<LobbyTableDto>>;

public sealed class GetLobbyQueryHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    TableManager tableManager) : IRequestHandler<GetLobbyQuery, IReadOnlyList<LobbyTableDto>>
{
    public async Task<IReadOnlyList<LobbyTableDto>> Handle(GetLobbyQuery query, CancellationToken ct = default)
    {
        var tables = await uow.Tables.ListAsync(new ActiveTablesSpec(), ct);
        var result = new List<LobbyTableDto>(tables.Count);

        foreach (var t in tables)
        {
            var seats = tableManager.GetSeats(t.Id);
            var latestRound = seats.Count == 0 ? null : sessionStore.Get(t.Id)?.CurrentRound;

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
                PlayersCount: seats.Count));
        }

        return result;
    }
}
