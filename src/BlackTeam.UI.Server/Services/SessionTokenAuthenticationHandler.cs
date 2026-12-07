using BlackTeam.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace BlackTeam.UI.Server.Services;

public sealed partial class DataProtectionSessionTokenService
{
    public sealed class SessionTokenAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        ISessionTokenService tokenService)
       : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string SchemeName = "SessionToken";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var token = ExtractToken();
            if (string.IsNullOrWhiteSpace(token))
                return Task.FromResult(AuthenticateResult.NoResult());

            if (!tokenService.TryValidateToken(token, out var playerId))
                return Task.FromResult(AuthenticateResult.Fail("Invalid or expired session token."));

            var claims = new[]
            {
            new Claim(ClaimTypes.NameIdentifier, playerId.ToString())
        };
            var identity = new ClaimsIdentity(claims, SchemeName);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, SchemeName);

            return Task.FromResult(AuthenticateResult.Success(ticket));
        }

        private string? ExtractToken()
        {
            var authHeader = Request.Headers.Authorization.ToString();
            if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return authHeader["Bearer ".Length..].Trim();

            if (Request.Path.StartsWithSegments(HubMethods.HubUrl) &&
                Request.Query.TryGetValue("access_token", out var accessToken))
            {
                return accessToken.ToString();
            }

            return null;
        }
    }
}
