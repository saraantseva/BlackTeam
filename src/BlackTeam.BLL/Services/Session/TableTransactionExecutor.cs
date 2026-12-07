using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.DAL.Abstractions;

namespace BlackTeam.BLL.Services.Session;

internal sealed class TableTransactionExecutor(IUnitOfWork uow) : ITableTransactionExecutor
{
    private const int MaxConcurrencyRetries = 3;

    public async Task ExecuteAsync(
        TableSession session,
        Func<CancellationToken, Task> action,
        CancellationToken ct = default)
    {
        await ExecuteAsync(session, async token =>
        {
            await action(token);
            return true;
        }, ct);
    }

    public async Task<T> ExecuteAsync<T>(
        TableSession session,
        Func<CancellationToken, Task<T>> action,
        CancellationToken ct = default)
    {
        for (var attempt = 1; ; attempt++)
        {
            var snapshot = session.CreateSnapshot();

            await uow.BeginTransactionAsync(ct);
            try
            {
                var result = await action(ct);
                await uow.CommitAsync(ct);
                return result;
            }
            catch (Exception ex) when (attempt < MaxConcurrencyRetries && uow.IsConcurrencyException(ex))
            {
                session.RestoreSnapshot(snapshot);
                await uow.RollbackAsync(CancellationToken.None);
                uow.ClearChangeTracker();
                await Task.Delay(Random.Shared.Next(15, 50), ct);
            }
            catch
            {
                session.RestoreSnapshot(snapshot);
                await uow.RollbackAsync(CancellationToken.None);
                uow.ClearChangeTracker();
                throw;
            }
        }
    }
}