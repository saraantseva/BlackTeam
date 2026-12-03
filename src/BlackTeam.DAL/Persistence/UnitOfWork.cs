using BlackTeam.BLL.Abstractions;
using Microsoft.EntityFrameworkCore.Storage;

namespace BlackTeam.DAL.Persistence;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly BlackjackDbContext _dbContext;
    private IDbContextTransaction? _currentTransaction;

    public IPlayerRepository Players { get; }
    public IGameTableRepository Tables { get; }
    public IShoeRepository Shoes { get; }
    public IGameRoundRepository Rounds { get; }
    public IHandRepository Hands { get; }
    public IBetRepository Bets { get; }

    public UnitOfWork(
        BlackjackDbContext dbContext,
        IPlayerRepository players,
        IGameTableRepository tables,
        IShoeRepository shoes,
        IGameRoundRepository rounds,
        IHandRepository hands,
        IBetRepository bets)
    {
        _dbContext = dbContext;
        Players = players;
        Tables = tables;
        Shoes = shoes;
        Rounds = rounds;
        Hands = hands;
        Bets = bets;
    }

    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        return await _dbContext.SaveChangesAsync(ct);
    }

    public async Task BeginTransactionAsync(CancellationToken ct = default)
    {
        if (_currentTransaction != null) return;
        _currentTransaction = await _dbContext.Database.BeginTransactionAsync(ct);
    }

    public async Task CommitAsync(CancellationToken ct = default)
    {
        try
        {
            await _dbContext.SaveChangesAsync(ct);
            if (_currentTransaction != null)
            {
                await _currentTransaction.CommitAsync(ct);
            }
        }
        finally
        {
            if (_currentTransaction != null)
            {
                await _currentTransaction.DisposeAsync();
                _currentTransaction = null;
            }
        }
    }

    public async Task RollbackAsync(CancellationToken ct = default)
    {
        try
        {
            if (_currentTransaction != null)
            {
                await _currentTransaction.RollbackAsync(ct);
            }
        }
        finally
        {
            if (_currentTransaction != null)
            {
                await _currentTransaction.DisposeAsync();
                _currentTransaction = null;
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_currentTransaction != null)
        {
            await _currentTransaction.DisposeAsync();
        }
        await _dbContext.DisposeAsync();
    }
}