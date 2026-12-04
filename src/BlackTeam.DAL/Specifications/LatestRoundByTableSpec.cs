using Ardalis.Specification;
using BlackTeam.DAL.Entities;

namespace BlackTeam.DAL.Specifications
{
    public sealed class LatestRoundByTableSpec : Specification<GameRound>, ISingleResultSpecification<GameRound>
    {
        public LatestRoundByTableSpec(Guid tableId, bool asNoTracking = false)
        {
            Query.Where(r => r.TableId == tableId)
                 .OrderByDescending(r => r.RoundNumber)
                 .Include(r => r.Configuration)
                 .Include(r => r.Hands)
                 .ThenInclude(h => h.Bets)
                 .Take(1);

            if (asNoTracking) Query.AsNoTracking();
        }
    }
}