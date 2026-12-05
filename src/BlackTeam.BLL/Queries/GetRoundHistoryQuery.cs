using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services;
using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Specifications;
using MediatR;

namespace BlackTeam.BLL.Queries;

public sealed record GetRoundHistoryQuery(Guid TableId, int Take = 10) : IRequest<IReadOnlyList<TableStateDto>>;

public sealed class GetRoundHistoryQueryHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    GameStateMapper mapper) : IRequestHandler<GetRoundHistoryQuery, IReadOnlyList<TableStateDto>>
{
    public async Task<IReadOnlyList<TableStateDto>> Handle(GetRoundHistoryQuery query, CancellationToken ct = default)
    {
        var table = await uow.Tables.FirstOrDefaultAsync(
            new TableWithConfigurationSpec(query.TableId, asNoTracking: true), ct)
            ?? throw new InvalidOperationException("Table not found.");

        var rounds = sessionStore.Get(query.TableId)?.CompletedRounds.Take(query.Take).ToList() ?? [];
        if (rounds.Count == 0)
            return [];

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
