using BlackTeam.BLL.Services.Session;

namespace BlackTeam.BLL.Abstractions.Services;

public interface ITableSessionStore
{
    TableSession GetOrCreate(Guid tableId);
    TableSession? Get(Guid tableId);
    void Remove(Guid tableId);
    IReadOnlyList<Guid> GetActiveTableIds();
}