namespace BlackTeam.Contracts.Dtos
{
    public sealed record PlayerProfileDto(
        Guid Id,
        string Username,
        decimal Bankroll);
}
