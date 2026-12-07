using BlackTeam.BLL.Entities;
using BlackTeam.Contracts.Dtos;

namespace BlackTeam.BLL.Abstractions.Services;

public interface ITableStateBuilder
{
    Task<TableStateDto> BuildAsync(
        TableInfo table,
        GameRound? round,
        Shoe? shoe,
        CancellationToken ct = default);
}