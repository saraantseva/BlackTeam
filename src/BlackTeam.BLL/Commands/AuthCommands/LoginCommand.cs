using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services;
using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Abstractions;
using MediatR;

namespace BlackTeam.BLL.Commands.AuthCommands;

public sealed record LoginCommand(string UsernameOrEmail, string Password) : IRequest<PlayerProfileDto>;

public sealed class LoginCommandHandler(
    IUnitOfWork uow)
    : IRequestHandler<LoginCommand, PlayerProfileDto>
{
    public async Task<PlayerProfileDto> Handle(LoginCommand command, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(command.UsernameOrEmail) || string.IsNullOrWhiteSpace(command.Password))
            throw new InvalidOperationException("Invalid username/email or password.");

        var player = await uow.Players.GetByUsernameOrEmailAsync(command.UsernameOrEmail, ct);

        if (player is null || !PasswordHasher.Verify(command.Password, player.PasswordHash))
            throw new InvalidOperationException("Invalid username/email or password.");

        if (!player.IsActive)
            throw new InvalidOperationException("Player is not active.");

        return new PlayerProfileDto(player.Id, player.Username, player.Bankroll);
    }
}