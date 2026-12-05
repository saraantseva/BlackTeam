namespace BlackTeam.Contracts.AuthRequests;

public sealed record LoginRequest(
    string UsernameOrEmail,
    string Password);
