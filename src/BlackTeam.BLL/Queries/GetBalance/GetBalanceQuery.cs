using BlackTeam.BLL.Abstractions;
using BlackTeam.BLL.Abstractions.Cqrs;
using BlackTeam.Contracts.Dtos;

namespace BlackTeam.BLL.Queries.GetBalance;

public sealed record GetBalanceQuery(Guid PlayerId) : IQuery<PlayerProfileDto>;

public sealed class GetBalanceQueryHandler(IUnitOfWork uow)
    : IQueryHandler<GetBalanceQuery, PlayerProfileDto>
{
    public async Task<PlayerProfileDto> HandleAsync(GetBalanceQuery query, CancellationToken ct = default)
    {
        var player = await uow.Players.GetByIdAsync(query.PlayerId, ct)
            ?? throw new InvalidOperationException("Player not found.");

        return new PlayerProfileDto(player.Id, player.Username, player.Bankroll);
    }
}