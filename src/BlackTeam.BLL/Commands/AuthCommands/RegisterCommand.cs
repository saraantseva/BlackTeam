using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Services;
using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Entities;
using MediatR;
using System.Net.Mail;

namespace BlackTeam.BLL.Commands.AuthCommands;

public sealed record RegisterCommand(string Username, string Email, string Password) : IRequest<PlayerProfileDto>;

public sealed class RegisterCommandHandler(
    IUnitOfWork uow,
    IClock clock)
    : IRequestHandler<RegisterCommand, PlayerProfileDto>
{
    private const decimal InitialBankroll = 5000m;

    public async Task<PlayerProfileDto> Handle(RegisterCommand command, CancellationToken ct = default)
    {
        var username = command.Username?.Trim() ?? string.Empty;
        var email = command.Email?.Trim().ToLowerInvariant() ?? string.Empty;

        if (username.Length < 3 || username.Length > 50)
            throw new InvalidOperationException("Username must be between 3 and 50 characters.");

        if (!IsValidEmail(email))
            throw new InvalidOperationException("Invalid email address.");

        if (string.IsNullOrWhiteSpace(command.Password) || command.Password.Length < 4)
            throw new InvalidOperationException("Password must be at least 4 characters.");

        var conflicts = await uow.Players.GetConflictsAsync(username, email, ct);
        ThrowIfConflictExists(conflicts, username, email);

        var player = new Player
        {
            Id = Guid.NewGuid(),
            Username = username,
            Email = email,
            PasswordHash = PasswordHasher.Hash(command.Password),
            Bankroll = InitialBankroll,
            IsActive = true,
            CreatedAt = clock.UtcNow
        };

        await uow.Players.AddAsync(player, ct);

        try
        {
            await uow.SaveChangesAsync(ct);
        }
        catch (Exception ex) when (uow.IsUniqueConstraintViolation(ex))
        {
            uow.ClearChangeTracker();
            var raceConflicts = await uow.Players.GetConflictsAsync(username, email, ct);
            ThrowIfConflictExists(raceConflicts, username, email);
            throw new InvalidOperationException("Username or email is already registered.");
        }

        return new PlayerProfileDto(player.Id, player.Username, player.Bankroll);
    }

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email) || email.Length > 100)
            return false;

        return MailAddress.TryCreate(email, out var parsed)
               && parsed.Address.Equals(email, StringComparison.OrdinalIgnoreCase)
               && parsed.Host.Contains('.');
    }

    private static void ThrowIfConflictExists(
        IReadOnlyList<Player> conflicts,
        string username,
        string email)
    {
        if (conflicts.Any(p => p.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Username is already taken.");

        if (conflicts.Any(p => p.Email.Equals(email, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Email is already registered.");
    }
}