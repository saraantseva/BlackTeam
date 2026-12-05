using BlackTeam.DAL.Entities;

namespace BlackTeam.DAL.Abstractions;

public interface IGameTableRepository
{
    Task<GameTable?> GetWithConfigurationAsync(Guid tableId, CancellationToken ct = default);
    Task<IReadOnlyList<GameTable>> GetActiveWithConfigurationAsync(CancellationToken ct = default);
}