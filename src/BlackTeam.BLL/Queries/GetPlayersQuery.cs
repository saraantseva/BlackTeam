using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Abstractions;
using MediatR;

namespace BlackTeam.BLL.Queries;

public sealed record GetPlayersQuery : IRequest<IReadOnlyList<PlayerProfileDto>>;

public sealed class GetPlayersQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetPlayersQuery, IReadOnlyList<PlayerProfileDto>>
{
    public async Task<IReadOnlyList<PlayerProfileDto>> Handle(GetPlayersQuery query, CancellationToken ct)
    {
        var players = await uow.Players.GetActiveReadOnlyAsync(ct);
        return players.Select(p => new PlayerProfileDto(p.Id, p.Username, p.Bankroll)).ToList();
    }
}