using Ardalis.Specification;
using BlackTeam.DAL.Entities;

namespace BlackTeam.DAL.Specifications;

public sealed class PlayerConflictSpec : Specification<Player>
{
    public PlayerConflictSpec(string username, string email)
    {
        var normUser = username.Trim().ToLowerInvariant();
        var normEmail = email.Trim().ToLowerInvariant();
        Query.Where(p => p.Username.ToLower() == normUser || p.Email.ToLower() == normEmail)
             .AsNoTracking();
    }
}
