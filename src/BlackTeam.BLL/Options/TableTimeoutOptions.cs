namespace BlackTeam.BLL.Options;

public sealed class TableTimeoutOptions
{
    public const string SectionName = "TableTimeouts";

    public TimeSpan DisconnectGracePeriod { get; init; } = TimeSpan.FromSeconds(30);
    public TimeSpan BettingTimeout { get; init; } = TimeSpan.FromSeconds(60);
    public TimeSpan PlayerTurnTimeout { get; init; } = TimeSpan.FromSeconds(45);
}