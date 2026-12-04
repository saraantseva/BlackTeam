using Ardalis.Specification;
using BlackTeam.DAL.Entities;

namespace BlackTeam.DAL.Specifications;

public sealed class ActiveTablesSpec : Specification<GameTable>
{
    public ActiveTablesSpec()
    {
        Query.Where(t => t.IsActive)
             .Include(t => t.Configuration)
             .AsNoTracking();
    }
}