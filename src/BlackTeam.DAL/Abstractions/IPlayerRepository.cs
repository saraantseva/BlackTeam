using BlackTeam.DAL.Entities;

namespace BlackTeam.DAL.Abstractions;

public interface IPlayerRepository
{
    Task<Player?> GetForUpdateAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Player>> GetForUpdateAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
    Task<Player?> GetReadOnlyByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Player>> GetReadOnlyByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
    Task<Player?> GetByUsernameOrEmailAsync(string usernameOrEmail, CancellationToken ct = default);
    Task<IReadOnlyList<Player>> GetConflictsAsync(string username, string email, CancellationToken ct = default);
    Task<IReadOnlyList<Player>> GetActiveReadOnlyAsync(CancellationToken ct = default);
    Task AddAsync(Player player, CancellationToken ct = default);
}