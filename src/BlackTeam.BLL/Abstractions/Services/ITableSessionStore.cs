using BlackTeam.BLL.Services;

namespace BlackTeam.BLL.Abstractions.Services;

public interface ITableSessionStore
{
    TableSession GetOrCreate(Guid tableId);
    TableSession? Get(Guid tableId);
    void Remove(Guid tableId);
    IReadOnlyList<TableSession> GetAllSnapshot();
}
