using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Cqrs;
using BlackTeam.BLL.Services;
using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Specifications;

namespace BlackTeam.BLL.Queries.GetRoundHistory;

public sealed record GetRoundHistoryQuery(Guid TableId, int Take = 10) : IQuery<IReadOnlyList<TableStateDto>>;

public sealed class GetRoundHistoryQueryHandler(
    IUnitOfWork uow,
    GameStateMapper mapper) : IQueryHandler<GetRoundHistoryQuery, IReadOnlyList<TableStateDto>>
{
    public async Task<IReadOnlyList<TableStateDto>> HandleAsync(GetRoundHistoryQuery query, CancellationToken ct = default)
    {
        var table = await uow.Tables.FirstOrDefaultAsync(
            new TableWithConfigurationSpec(query.TableId, asNoTracking: true), ct)
            ?? throw new InvalidOperationException("Table not found.");

        var rounds = await uow.Rounds.ListAsync(
            new CompletedRoundsByTableSpec(query.TableId, query.Take), ct);

        var playerIds = rounds
            .SelectMany(r => r.Hands)
            .Select(h => h.PlayerId)
            .Distinct()
            .ToList();

        var usernames = new Dictionary<Guid, string>();
        if (playerIds.Count > 0)
        {
            var players = await uow.Players.ListAsync(new PlayersByIdsSpec(playerIds), ct);
            foreach (var p in players)
                usernames[p.Id] = p.Username;
        }

        return rounds
            .Select(r => mapper.Map(table, r, shoe: null, usernames))
            .ToList();
    }
}