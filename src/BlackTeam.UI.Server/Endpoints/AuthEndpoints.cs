using BlackTeam.BLL.Commands.AuthCommands;
using BlackTeam.BLL.Queries;
using BlackTeam.Contracts.Dtos;
using BlackTeam.Contracts.Requests;
using BlackTeam.UI.Server.Services;
using MediatR;
using System.Security.Claims;

namespace BlackTeam.UI.Server.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/auth");

        group.MapPost("/register", async (
            RegisterRequest req,
            ISender sender,
            ISessionTokenService tokenService,
            CancellationToken ct) =>
        {
            try
            {
                var profile = await sender.Send(new RegisterCommand(req.Username, req.Email, req.Password), ct);
                var token = tokenService.CreateToken(profile.Id);
                return Results.Ok(new AuthResultDto(profile, token));
            }
            catch (InvalidOperationException ex)
            {
                return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status400BadRequest);
            }
        }).AllowAnonymous();

        group.MapPost("/login", async (
            LoginRequest req,
            ISender sender,
            ISessionTokenService tokenService,
            CancellationToken ct) =>
        {
            try
            {
                var profile = await sender.Send(new LoginCommand(req.UsernameOrEmail, req.Password), ct);
                var token = tokenService.CreateToken(profile.Id);
                return Results.Ok(new AuthResultDto(profile, token));
            }
            catch (InvalidOperationException ex)
            {
                return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status401Unauthorized);
            }
        }).AllowAnonymous();

        group.MapGet("/me", async (
            ClaimsPrincipal user,
            ISender sender,
            CancellationToken ct) =>
        {
            var rawId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(rawId, out var playerId) || playerId == Guid.Empty)
                return Results.Unauthorized();

            try
            {
                var profile = await sender.Send(new AuthenticatePlayerQuery(playerId), ct);
                return Results.Ok(profile);
            }
            catch (InvalidOperationException ex)
            {
                return Results.Problem(detail: ex.Message, statusCode: StatusCodes.Status401Unauthorized);
            }
        }).RequireAuthorization();

        return endpoints;
    }
}