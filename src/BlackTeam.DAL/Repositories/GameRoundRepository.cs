using BlackTeam.BLL.Abstractions;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Persistence;

namespace BlackTeam.DAL.Repositories;

public sealed class GameRoundRepository : EfRepository<GameRound>, IGameRoundRepository
{
    public GameRoundRepository(BlackjackDbContext dbContext) : base(dbContext)
    {
    }
}