namespace BlackTeam.Contracts;

public static class RoundStatuses
{
    public const string Waiting = "Waiting";
    public const string Betting = "Betting";
    public const string Dealing = "Dealing";
    public const string PlayerTurn = "PlayerTurn";
    public const string DealerTurn = "DealerTurn";
    public const string Settling = "Settling";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";
}

public static class HandStatuses
{
    public const string Active = "Active";
    public const string Stood = "Stood";
    public const string Busted = "Busted";
    public const string Blackjack = "Blackjack";
    public const string Surrendered = "Surrendered";
    public const string Settled = "Settled";
}