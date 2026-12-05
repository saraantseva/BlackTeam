namespace BlackTeam.DAL.Entities;

public sealed class Player
{
    public Guid Id { get; private set; }
    public string Username { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public decimal Bankroll { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Player() { }

    public Player(string username, string email, string passwordHash, decimal bankroll)
    {
        if (string.IsNullOrWhiteSpace(username))
            throw new ArgumentException("Username is required.", nameof(username));
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email is required.", nameof(email));
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("Password hash is required.", nameof(passwordHash));

        Id = Guid.NewGuid();
        Username = username.Trim();
        Email = email.Trim().ToLowerInvariant();
        PasswordHash = passwordHash;
        Bankroll = bankroll;
        IsActive = true;
        CreatedAt = DateTime.UtcNow;
    }

    public bool CanAfford(decimal amount) => Bankroll >= amount;

    public void DeductBet(decimal amount)
    {
        if (!CanAfford(amount)) throw new InvalidOperationException("Insufficient funds.");
        Bankroll -= amount;
    }

    public void AddPayout(decimal amount)
    {
        Bankroll += amount;
    }
}
