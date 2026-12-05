namespace BlackTeam.Contracts;

public static class SessionTimeouts
{
    public static readonly TimeSpan DisconnectGracePeriod = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan BettingTimeout = TimeSpan.FromSeconds(60);
    public static readonly TimeSpan PlayerTurnTimeout = TimeSpan.FromSeconds(45);
}