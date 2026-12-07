namespace BlackTeam.DAL.Entities;

public sealed class Player
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public decimal Bankroll { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}