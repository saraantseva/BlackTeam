using BlackTeam.Contracts.Dtos;

namespace BlackTeam.BLL.Abstractions.Services;

public interface ILobbyBuilder
{
    Task<IReadOnlyList<LobbyTableDto>> BuildAsync(CancellationToken ct = default);
}
