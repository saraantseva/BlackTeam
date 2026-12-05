using BlackTeam.BLL.Abstractions;
using BlackTeam.Contracts.Dtos;
using MediatR;

namespace BlackTeam.BLL.Queries;

public sealed record GetPlayersQuery : IRequest<IReadOnlyList<PlayerProfileDto>>;

public sealed class GetPlayersQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetPlayersQuery, IReadOnlyList<PlayerProfileDto>>
{
    public async Task<IReadOnlyList<PlayerProfileDto>> Handle(GetPlayersQuery query, CancellationToken ct)
    {
        var players = await uow.Players.ListAsync(ct);
        return players
            .Where(p => p.IsActive)
            .Select(p => new PlayerProfileDto(p.Id, p.Username, p.Bankroll))
            .ToList();
    }
}
