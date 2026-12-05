using BlackTeam.DAL.Abstractions;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BlackTeam.DAL.Repositories;

internal sealed class GameTableRepository(BlackjackDbContext dbContext) : IGameTableRepository
{
    public async Task<GameTable?> GetWithConfigurationAsync(Guid tableId, CancellationToken ct = default)
    {
        return await dbContext.GameTables
            .AsNoTracking()
            .Include(t => t.Configuration)
            .FirstOrDefaultAsync(t => t.Id == tableId, ct);
    }

    public async Task<IReadOnlyList<GameTable>> GetActiveWithConfigurationAsync(CancellationToken ct = default)
    {
        return await dbContext.GameTables
            .AsNoTracking()
            .Where(t => t.IsActive)
            .Include(t => t.Configuration)
            .ToListAsync(ct);
    }
}