namespace BlackTeam.Contracts;

public static class HubMethods
{
    public const string HubUrl = "/hubs/game";

    public const string TableStateUpdated = nameof(TableStateUpdated);
    public const string LobbyUpdated = nameof(LobbyUpdated);

    public static string TableGroup(Guid tableId) => $"table-{tableId}";
}