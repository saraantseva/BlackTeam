using Ardalis.Specification;
using BlackTeam.DAL.Entities;

namespace BlackTeam.DAL.Specifications
{
    public sealed class TableWithConfigurationSpec : Specification<GameTable>, ISingleResultSpecification<GameTable>
    {
        public TableWithConfigurationSpec(Guid tableId, bool asNoTracking = false)
        {
            Query.Where(t => t.Id == tableId)
                 .Include(t => t.Configuration);

            if (asNoTracking) Query.AsNoTracking();
        }
    }
}