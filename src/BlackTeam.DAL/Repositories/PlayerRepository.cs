using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BlackTeam.DAL.Repositories;

internal sealed class PlayerRepository(BlackjackDbContext dbContext) : IPlayerRepository
{
    public async Task<Player?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await dbContext.Players.FindAsync([id], ct);

    public async Task<Player?> GetByIdAsync(Guid id, bool asNoTracking, CancellationToken ct = default)
    {
        if (!asNoTracking)
            return await GetByIdAsync(id, ct);

        return await dbContext.Players
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<IReadOnlyList<Player>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        bool asNoTracking = true,
        CancellationToken ct = default)
    {
        if (ids.Count == 0)
            return [];

        var query = dbContext.Players.Where(p => ids.Contains(p.Id));
        if (asNoTracking)
            query = query.AsNoTracking();

        return await query.ToListAsync(ct);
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

    public async Task<IReadOnlyList<Player>> GetActiveAsync(CancellationToken ct = default)
    {
        return await dbContext.Players
            .AsNoTracking()
            .Where(p => p.IsActive)
            .ToListAsync(ct);
    }

    public async Task AddAsync(Player player, CancellationToken ct = default)
        => await dbContext.Players.AddAsync(player, ct);
}