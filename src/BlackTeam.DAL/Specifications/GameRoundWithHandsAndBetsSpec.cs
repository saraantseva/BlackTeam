using Ardalis.Specification;
using BlackTeam.DAL.Entities;

namespace BlackTeam.DAL.Specifications;

public sealed class GameRoundWithHandsAndBetsSpec : Specification<GameRound>
{
    public GameRoundWithHandsAndBetsSpec(Guid roundId)
    {
        Query.Where(r => r.Id == roundId)
             .Include(r => r.Configuration)
             .Include(r => r.Hands)
             .ThenInclude(h => h.Bets);
    }
}