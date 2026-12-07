namespace BlackTeam.DAL.Abstractions;

public interface IUnitOfWork : IAsyncDisposable
{
    IPlayerRepository Players { get; }
    IGameTableRepository Tables { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task BeginTransactionAsync(CancellationToken ct = default);
    Task CommitAsync(CancellationToken ct = default);
    Task RollbackAsync(CancellationToken ct = default);
    bool IsConcurrencyException(Exception exception);
    bool IsUniqueConstraintViolation(Exception exception);
    void ClearChangeTracker();
}