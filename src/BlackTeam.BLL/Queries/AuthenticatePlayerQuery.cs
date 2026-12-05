using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Abstractions;
using MediatR;

namespace BlackTeam.BLL.Queries;

public sealed record AuthenticatePlayerQuery(Guid PlayerId) : IRequest<PlayerProfileDto>;

public sealed class AuthenticatePlayerQueryHandler(IUnitOfWork uow)
    : IRequestHandler<AuthenticatePlayerQuery, PlayerProfileDto>
{
    public async Task<PlayerProfileDto> Handle(AuthenticatePlayerQuery query, CancellationToken ct)
    {
        var player = await uow.Players.GetByIdAsync(query.PlayerId, asNoTracking: true, ct)
            ?? throw new InvalidOperationException("Player not found.");

        if (!player.IsActive)
            throw new InvalidOperationException("Player is not active.");

        return new PlayerProfileDto(player.Id, player.Username, player.Bankroll);
    }
}