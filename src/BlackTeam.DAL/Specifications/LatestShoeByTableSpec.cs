using Ardalis.Specification;
using BlackTeam.DAL.Entities;

namespace BlackTeam.DAL.Specifications
{
    public sealed class LatestShoeByTableSpec : Specification<Shoe>, ISingleResultSpecification<Shoe>
    {
        public LatestShoeByTableSpec(Guid tableId, bool asNoTracking = false)
        {
            Query.Where(s => s.TableId == tableId)
                 .OrderByDescending(s => s.CreatedAt)
                 .Take(1);

            if (asNoTracking) Query.AsNoTracking();
        }
    }
}