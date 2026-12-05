namespace BlackTeam.Contracts.AuthRequests;

public sealed record RegisterRequest(
    string Username,
    string Email,
    string Password);
