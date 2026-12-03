using BlackTeam.BLL.Abstractions;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Persistence;

namespace BlackTeam.DAL.Repositories;

public sealed class BetRepository : EfRepository<Bet>, IBetRepository
{
    public BetRepository(BlackjackDbContext dbContext) : base(dbContext)
    {
    }
}