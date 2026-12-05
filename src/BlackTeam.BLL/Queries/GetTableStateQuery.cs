using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.Contracts.Dtos;
using BlackTeam.DAL.Abstractions;
using MediatR;

namespace BlackTeam.BLL.Queries;

public sealed record GetTableStateQuery(Guid TableId) : IRequest<TableStateDto>;

public sealed class GetTableStateQueryHandler(
    IUnitOfWork uow,
    ITableSessionStore sessionStore,
    ITableStateBuilder stateBuilder) : IRequestHandler<GetTableStateQuery, TableStateDto>
{
    public async Task<TableStateDto> Handle(GetTableStateQuery query, CancellationToken ct = default)
    {
        var table = await uow.Tables.GetWithConfigurationAsync(query.TableId, ct)
            ?? throw new InvalidOperationException("Table not found.");

        var session = sessionStore.Get(query.TableId);
        return await stateBuilder.BuildAsync(table, session?.CurrentRound, session?.CurrentShoe, ct);
    }
}
