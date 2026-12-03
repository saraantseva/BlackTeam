using Ardalis.Specification;
using Ardalis.Specification.EntityFrameworkCore;
using BlackTeam.DAL.Persistence;

namespace BlackTeam.DAL.Repositories;

public class EfRepository<T> : RepositoryBase<T>, IRepositoryBase<T> where T : class
{
    protected readonly BlackjackDbContext DbContext;

    public EfRepository(BlackjackDbContext dbContext) : base(dbContext)
    {
        DbContext = dbContext;
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return Task.FromResult(0);
    }
}