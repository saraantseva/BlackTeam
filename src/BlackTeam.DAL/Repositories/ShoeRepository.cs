using BlackTeam.BLL.Abstractions;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Persistence;

namespace BlackTeam.DAL.Repositories;

public sealed class ShoeRepository : EfRepository<Shoe>, IShoeRepository
{
    public ShoeRepository(BlackjackDbContext dbContext) : base(dbContext)
    {
    }
}