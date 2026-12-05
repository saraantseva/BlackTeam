using BlackTeam.BLL.Entities;
using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Entities;

namespace BlackTeam.BLL.Abstractions.Services;

public interface ITableStateBuilder
{
    Task<TableStateDto> BuildAsync(
        GameTable table,
        GameRound? round,
        Shoe? shoe,
        CancellationToken ct = default);
}
