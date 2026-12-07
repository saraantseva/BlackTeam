using System.Diagnostics.Contracts;

namespace BlackTeam.BLL.Entities;

public readonly record struct PlayerWallet
{
    public decimal Balance { get; }

    public PlayerWallet(decimal balance)
    {
        if (balance < 0m)
            throw new ArgumentOutOfRangeException(nameof(balance), "Balance cannot be negative.");

        Balance = balance;
    }

    [Pure]
    public bool CanAfford(decimal amount) => amount > 0m && Balance >= amount;

    [Pure]
    public PlayerWallet DeductBet(decimal amount)
    {
        if (amount <= 0m)
            throw new ArgumentOutOfRangeException(nameof(amount), "Bet amount must be positive.");
        if (Balance < amount)
            throw new InvalidOperationException("Insufficient funds.");

        return new PlayerWallet(Balance - amount);
    }

    [Pure]
    public PlayerWallet AddPayout(decimal amount)
    {
        if (amount < 0m)
            throw new ArgumentOutOfRangeException(nameof(amount), "Payout amount cannot be negative.");

        return new PlayerWallet(Balance + amount);
    }
}