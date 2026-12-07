using Microsoft.AspNetCore.DataProtection;

namespace BlackTeam.UI.Server.Services;

public interface ISessionTokenService
{
    string CreateToken(Guid playerId);
    bool TryValidateToken(string token, out Guid playerId);
}

public sealed partial class DataProtectionSessionTokenService(IDataProtectionProvider provider)
    : ISessionTokenService
{
    private static readonly TimeSpan TokenLifetime = TimeSpan.FromDays(7);
    private readonly ITimeLimitedDataProtector _protector = provider
        .CreateProtector("BlackTeam.SessionToken.v1")
        .ToTimeLimitedDataProtector();

    public string CreateToken(Guid playerId)
        => _protector.Protect(playerId.ToString("N"), TokenLifetime);

    public bool TryValidateToken(string token, out Guid playerId)
    {
        playerId = Guid.Empty;
        if (string.IsNullOrWhiteSpace(token))
            return false;

        try
        {
            var raw = _protector.Unprotect(token);
            return Guid.TryParseExact(raw, "N", out playerId);
        }
        catch
        {
            return false;
        }
    }
}
