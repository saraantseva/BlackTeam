namespace BlackTeam.BLL.Abstractions;

public interface IUnitOfWork : IAsyncDisposable
{
    IPlayerRepository Players { get; }
    IGameTableRepository Tables { get; }
    IShoeRepository Shoes { get; }
    IGameRoundRepository Rounds { get; }
    IHandRepository Hands { get; }
    IBetRepository Bets { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);
    Task BeginTransactionAsync(CancellationToken ct = default);
    Task CommitAsync(CancellationToken ct = default);
    Task RollbackAsync(CancellationToken ct = default);
}