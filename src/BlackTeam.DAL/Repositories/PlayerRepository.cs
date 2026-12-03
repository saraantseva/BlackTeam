using BlackTeam.BLL.Abstractions;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Persistence;

namespace BlackTeam.DAL.Repositories;

public sealed class PlayerRepository : EfRepository<Player>, IPlayerRepository
{
    public PlayerRepository(BlackjackDbContext dbContext) : base(dbContext)
    {
    }
}