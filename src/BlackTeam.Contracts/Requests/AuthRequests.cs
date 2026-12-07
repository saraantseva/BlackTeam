namespace BlackTeam.Contracts.Requests
{
    public sealed record LoginRequest(
        string UsernameOrEmail,
        string Password);

    public sealed record RegisterRequest(
        string Username,
        string Email,
        string Password);

}
