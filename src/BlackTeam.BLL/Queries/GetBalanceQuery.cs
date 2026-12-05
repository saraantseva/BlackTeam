using BlackTeam.BLL.Abstractions;
using BlackTeam.Contracts.Dtos;
using MediatR;

namespace BlackTeam.BLL.Queries;

public sealed record GetBalanceQuery(Guid PlayerId) : IRequest<PlayerProfileDto>;

public sealed class GetBalanceQueryHandler(IUnitOfWork uow)
    : IRequestHandler<GetBalanceQuery, PlayerProfileDto>
{
    public async Task<PlayerProfileDto> Handle(GetBalanceQuery query, CancellationToken ct)
    {
        var player = await uow.Players.GetByIdAsync(query.PlayerId, ct)
            ?? throw new InvalidOperationException("Player not found.");

        return new PlayerProfileDto(player.Id, player.Username, player.Bankroll);
    }
}
