using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Cqrs;
using BlackTeam.Contracts.Dtos;

namespace BlackTeam.BLL.Queries.GetPlayers
{
    public sealed record GetPlayersQuery : IQuery<IReadOnlyList<PlayerProfileDto>>;

    public sealed class GetPlayersQueryHandler(IUnitOfWork uow)
        : IQueryHandler<GetPlayersQuery, IReadOnlyList<PlayerProfileDto>>
    {
        public async Task<IReadOnlyList<PlayerProfileDto>> HandleAsync(GetPlayersQuery query, CancellationToken ct = default)
        {
            var players = await uow.Players.ListAsync(ct);
            return players
                .Where(p => p.IsActive)
                .Select(p => new PlayerProfileDto(p.Id, p.Username, p.Bankroll))
                .ToList();
        }
    }
}
