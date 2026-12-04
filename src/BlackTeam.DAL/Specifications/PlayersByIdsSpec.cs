using Ardalis.Specification;
using BlackTeam.DAL.Entities;

namespace BlackTeam.DAL.Specifications
{
    public sealed class PlayersByIdsSpec : Specification<Player>
    {
        public PlayersByIdsSpec(IReadOnlyCollection<Guid> ids)
        {
            Query.Where(p => ids.Contains(p.Id))
                 .AsNoTracking();
        }
    }
}