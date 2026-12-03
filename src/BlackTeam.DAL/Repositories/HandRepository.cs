using BlackTeam.BLL.Abstractions;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Persistence;

namespace BlackTeam.DAL.Repositories;

public sealed class HandRepository : EfRepository<Hand>, IHandRepository
{
    public HandRepository(BlackjackDbContext dbContext) : base(dbContext)
    {
    }
}