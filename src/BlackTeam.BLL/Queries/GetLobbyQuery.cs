using BlackTeam.BLL.Services.Game;
using BlackTeam.BLL.Services.Mapping;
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

        foreach (var tableEntity in tables)
        {
            var table = tableEntity.ToDomain();
            var summary = tableManager.GetLobbySummary(table.Id);

            result.Add(new LobbyTableDto(
                Id: table.Id,
                Name: table.Name,
                MinBet: table.Rules.MinBet,
                MaxBet: table.Rules.MaxBet,
                DeckCount: table.Rules.DeckCount,
                DealerHitsSoft17: table.Rules.DealerHitsSoft17,
                AllowSurrender: table.Rules.AllowSurrender,
                AllowDoubleAfterSplit: table.Rules.AllowDoubleAfterSplit,
                MaxSplits: table.Rules.MaxSplits,
                IsActive: table.IsActive,
                CurrentRoundStatus: summary.CurrentRoundStatus,
                PlayersCount: summary.PlayersCount));
        }

        return result;
    }
}