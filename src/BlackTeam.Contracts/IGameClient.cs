using BlackTeam.Contracts.Dtos;

namespace BlackTeam.Contracts;

public interface IGameClient
{
    Task TableStateUpdated(TableStateDto state);
    Task LobbyUpdated(IReadOnlyList<LobbyTableDto> lobby);
    Task Error(string message);
}