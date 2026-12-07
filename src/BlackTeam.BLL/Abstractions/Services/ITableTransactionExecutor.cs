using BlackTeam.BLL.Services.Session;

namespace BlackTeam.BLL.Abstractions.Services;

public interface ITableTransactionExecutor
{
    Task ExecuteAsync(
        TableSession session,
        Func<CancellationToken, Task> action,
        CancellationToken ct = default);

    Task<T> ExecuteAsync<T>(
        TableSession session,
        Func<CancellationToken, Task<T>> action,
        CancellationToken ct = default);
}