using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services.Mapping;
using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Abstractions;
using MediatR;

namespace BlackTeam.BLL.Queries;

public sealed record GetRoundHistoryQuery(Guid TableId, int Take = 10) : IRequest<IReadOnlyList<TableStateDto>>, ITableCommand;

public sealed class GetRoundHistoryQueryHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    GameStateMapper mapper) : IRequestHandler<GetRoundHistoryQuery, IReadOnlyList<TableStateDto>>
{
    public async Task<IReadOnlyList<TableStateDto>> Handle(GetRoundHistoryQuery query, CancellationToken ct = default)
    {
        var table = (await uow.Tables.GetWithConfigurationAsync(query.TableId, ct))?.ToDomain()
            ?? throw new InvalidOperationException("Table not found.");

        var rounds = sessionStore.Get(query.TableId)?.GetCompletedRoundsSnapshot(query.Take) ?? [];
        if (rounds.Count == 0)
            return [];

        var playerIds = rounds
            .SelectMany(r => r.Hands)
            .Select(h => h.PlayerId)
            .Distinct()
            .ToList();

        var players = await uow.Players.GetReadOnlyByIdsAsync(playerIds, ct);
        var usernames = players.ToDictionary(p => p.Id, p => p.Username);

        return rounds
            .Select(r => mapper.Map(table, r, shoe: null, usernames))
            .ToList();
    }
}