using BlackTeam.BLL.Abstractions;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Persistence;

namespace BlackTeam.DAL.Repositories;

public sealed class GameTableRepository : EfRepository<GameTable>, IGameTableRepository
{
    public GameTableRepository(BlackjackDbContext dbContext) : base(dbContext)
    {
    }
}