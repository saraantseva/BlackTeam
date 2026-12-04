using Ardalis.Specification;
using BlackTeam.DAL.Entities;
using BlackTeam.DAL.Enums;

namespace BlackTeam.DAL.Specifications
{
    public sealed class CompletedRoundsByTableSpec : Specification<GameRound>
    {
        public CompletedRoundsByTableSpec(Guid tableId, int take)
        {
            Query.Where(r => r.TableId == tableId && r.Status == RoundStatus.Completed)
                 .OrderByDescending(r => r.RoundNumber)
                 .Include(r => r.Configuration)
                 .Include(r => r.Hands)
                 .ThenInclude(h => h.Bets)
                 .Take(take)
                 .AsNoTracking();
        }
    }
}