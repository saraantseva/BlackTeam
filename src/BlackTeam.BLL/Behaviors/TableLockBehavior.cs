using BlackTeam.BLL.Abstractions.Commands;
using BlackTeam.BLL.Services.Session;
using MediatR;

namespace BlackTeam.BLL.Behaviors;

public sealed class TableLockBehavior<TRequest, TResponse>(
    RoundLockService lockService) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken ct)
    {
        if (request is not ITableCommand tableCommand)
            return await next(ct);

        await using var _ = await lockService.AcquireTableLockAsync(tableCommand.TableId, ct);
        return await next(ct);
    }
}
