using BlackTeam.DAL.Entities;

namespace BlackTeam.DAL.Abstractions;

public interface IPlayerRepository
{
    Task<Player?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Player?> GetByIdAsync(Guid id, bool asNoTracking, CancellationToken ct = default);
    Task<IReadOnlyList<Player>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, bool asNoTracking = true, CancellationToken ct = default);
    Task<Player?> GetByUsernameOrEmailAsync(string usernameOrEmail, CancellationToken ct = default);
    Task<IReadOnlyList<Player>> GetConflictsAsync(string username, string email, CancellationToken ct = default);
    Task<IReadOnlyList<Player>> GetActiveAsync(CancellationToken ct = default);
    Task AddAsync(Player player, CancellationToken ct = default);
}