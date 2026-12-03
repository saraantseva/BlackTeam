namespace BlackTeam.DAL.Entities;

public sealed class Player
{
    public Guid Id { get; private set; }
    public string Username { get; private set; }
    public string Email { get; private set; }
    public decimal Bankroll { get; private set; }
    public bool IsActive { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private Player() { }

    public Player(string username, string email, decimal bankroll)
    {
        Id = Guid.NewGuid();
        Username = username;
        Email = email;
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