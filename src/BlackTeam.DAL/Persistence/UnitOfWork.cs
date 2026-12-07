using BlackTeam.DAL.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;

namespace BlackTeam.DAL.Persistence;

internal sealed class UnitOfWork(
    BlackjackDbContext dbContext,
    IPlayerRepository players,
    IGameTableRepository tables) : IUnitOfWork
{
    private IDbContextTransaction? _currentTransaction;

    public IPlayerRepository Players { get; } = players;
    public IGameTableRepository Tables { get; } = tables;

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => dbContext.SaveChangesAsync(ct);

    public async Task BeginTransactionAsync(CancellationToken ct = default)
    {
        if (_currentTransaction is not null) return;
        _currentTransaction = await dbContext.Database.BeginTransactionAsync(ct);
    }

    public async Task CommitAsync(CancellationToken ct = default)
    {
        if (_currentTransaction is null)
        {
            await dbContext.SaveChangesAsync(ct);
            return;
        }

        try
        {
            await dbContext.SaveChangesAsync(ct);
            await _currentTransaction.CommitAsync(ct);
        }
        catch
        {
            await _currentTransaction.RollbackAsync(CancellationToken.None);
            throw;
        }
        finally
        {
            await _currentTransaction.DisposeAsync();
            _currentTransaction = null;
        }
    }

    public async Task RollbackAsync(CancellationToken ct = default)
    {
        if (_currentTransaction is null) return;

        try
        {
            await _currentTransaction.RollbackAsync(ct);
        }
        finally
        {
            await _currentTransaction.DisposeAsync();
            _currentTransaction = null;
        }
    }

    public bool IsConcurrencyException(Exception exception)
        => exception is DbUpdateConcurrencyException;

    public bool IsUniqueConstraintViolation(Exception exception)
        => exception is DbUpdateException
        {
            InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
        };

    public void ClearChangeTracker()
        => dbContext.ChangeTracker.Clear();

    public async ValueTask DisposeAsync()
    {
        if (_currentTransaction is not null)
            await _currentTransaction.DisposeAsync();

        await dbContext.DisposeAsync();
    }
}