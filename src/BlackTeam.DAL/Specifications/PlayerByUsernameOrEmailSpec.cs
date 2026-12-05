using Ardalis.Specification;
using BlackTeam.DAL.Entities;

namespace BlackTeam.DAL.Specifications;

public sealed class PlayerByUsernameOrEmailSpec : Specification<Player>, ISingleResultSpecification<Player>
{
    public PlayerByUsernameOrEmailSpec(string usernameOrEmail)
    {
        var normalized = usernameOrEmail.Trim().ToLowerInvariant();
        Query.Where(p => p.Username.ToLower() == normalized || p.Email.ToLower() == normalized);
    }
}
