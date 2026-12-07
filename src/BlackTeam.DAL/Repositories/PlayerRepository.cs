using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BlackTeam.DAL.Repositories;

internal sealed class PlayerRepository(BlackjackDbContext dbContext) : IPlayerRepository
{
    public async Task<Player?> GetForUpdateAsync(Guid id, CancellationToken ct = default)
        => await dbContext.Players.FindAsync([id], ct);

    public async Task<IReadOnlyList<Player>> GetForUpdateAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct = default)
    {
        if (ids.Count == 0)
            return [];

        return await dbContext.Players
            .Where(p => ids.Contains(p.Id))
            .ToListAsync(ct);
    }

    public async Task<Player?> GetReadOnlyByIdAsync(Guid id, CancellationToken ct = default)
        => await dbContext.Players
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Player>> GetReadOnlyByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct = default)
    {
        if (ids.Count == 0)
            return [];

        return await dbContext.Players
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .ToListAsync(ct);
    }

    public async Task<Player?> GetByUsernameOrEmailAsync(string usernameOrEmail, CancellationToken ct = default)
    {
        var normalized = usernameOrEmail.Trim().ToLowerInvariant();

        return await dbContext.Players
            .AsNoTracking()
            .FirstOrDefaultAsync(
                p => p.Username.ToLower() == normalized || p.Email.ToLower() == normalized,
                ct);
    }

    public async Task<IReadOnlyList<Player>> GetConflictsAsync(
        string username,
        string email,
        CancellationToken ct = default)
    {
        var normUser = username.Trim().ToLowerInvariant();
        var normEmail = email.Trim().ToLowerInvariant();

        return await dbContext.Players
            .AsNoTracking()
            .Where(p => p.Username.ToLower() == normUser || p.Email.ToLower() == normEmail)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Player>> GetActiveReadOnlyAsync(CancellationToken ct = default)
        => await dbContext.Players
            .AsNoTracking()
            .Where(p => p.IsActive)
            .ToListAsync(ct);

    public async Task AddAsync(Player player, CancellationToken ct = default)
        => await dbContext.Players.AddAsync(player, ct);
}