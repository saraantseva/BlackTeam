using BlackTeam.BLL.Services.Game;
using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Abstractions;
using MediatR;

namespace BlackTeam.BLL.Queries;

public sealed record GetLobbyQuery : IRequest<IReadOnlyList<LobbyTableDto>>;

public sealed class GetLobbyQueryHandler(
    IUnitOfWork uow,
    TableManager tableManager) : IRequestHandler<GetLobbyQuery, IReadOnlyList<LobbyTableDto>>
{
    public async Task<IReadOnlyList<LobbyTableDto>> Handle(GetLobbyQuery query, CancellationToken ct = default)
    {
        var tables = await uow.Tables.GetActiveWithConfigurationAsync(ct);
        var result = new List<LobbyTableDto>(tables.Count);

        foreach (var t in tables)
        {
            var summary = tableManager.GetLobbySummary(t.Id);

            result.Add(new LobbyTableDto(
                Id: t.Id,
                Name: t.Name,
                MinBet: t.Configuration.MinBet,
                MaxBet: t.Configuration.MaxBet,
                DeckCount: t.Configuration.DeckCount,
                DealerHitsSoft17: t.Configuration.DealerHitsSoft17,
                AllowSurrender: t.Configuration.AllowSurrender,
                AllowDoubleAfterSplit: t.Configuration.AllowDoubleAfterSplit,
                MaxSplits: t.Configuration.MaxSplits,
                IsActive: t.IsActive,
                CurrentRoundStatus: summary.CurrentRoundStatus,
                PlayersCount: summary.PlayersCount));
        }

        return result;
    }
}
