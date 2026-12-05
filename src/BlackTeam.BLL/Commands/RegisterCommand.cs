using BlackTeam.BLL.Services;
using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Specifications;
using MediatR;

namespace BlackTeam.BLL.Commands;

public sealed record RegisterCommand(string Username, string Email, string Password) : IRequest<PlayerProfileDto>;

public sealed class RegisterCommandHandler(IUnitOfWork uow)
    : IRequestHandler<RegisterCommand, PlayerProfileDto>
{
    private const decimal InitialBankroll = 5000m;

    public async Task<PlayerProfileDto> Handle(RegisterCommand command, CancellationToken ct = default)
    {
        var username = command.Username?.Trim() ?? string.Empty;
        var email = command.Email?.Trim().ToLowerInvariant() ?? string.Empty;

        if (username.Length < 3 || username.Length > 50)
            throw new InvalidOperationException("Username must be between 3 and 50 characters.");

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new InvalidOperationException("Invalid email address.");

        if (string.IsNullOrWhiteSpace(command.Password) || command.Password.Length < 4)
            throw new InvalidOperationException("Password must be at least 4 characters.");

        var conflicts = await uow.Players.ListAsync(new PlayerConflictSpec(username, email), ct);
        if (conflicts.Any(p => p.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Username is already taken.");

        if (conflicts.Any(p => p.Email.Equals(email, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Email is already registered.");

        var player = new Player(username, email, PasswordHasher.Hash(command.Password), InitialBankroll);
        await uow.Players.AddAsync(player, ct);
        await uow.SaveChangesAsync(ct);

        return new PlayerProfileDto(player.Id, player.Username, player.Bankroll);
    }
}
