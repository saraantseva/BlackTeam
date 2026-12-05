using BlackTeam.BLL.Abstractions.Services;
using BlackTeam.BLL.Commands;
using BlackTeam.BLL.Commands.TableCommands;
using MediatR;

namespace BlackTeam.UI.Server.Services;

public sealed class RoundSessionMonitorService(
    IServiceScopeFactory scopeFactory,
    ITableSessionStore sessionStore,
    ILogger<RoundSessionMonitorService> logger) : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TickInterval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var tableIds = sessionStore.GetActiveTableIds();
            foreach (var tableId in tableIds)
            {
                if (stoppingToken.IsCancellationRequested)
                    break;

                try
                {
                    await using var scope = scopeFactory.CreateAsyncScope();
                    var sender = scope.ServiceProvider.GetRequiredService<ISender>();
                    await sender.Send(new ProcessTableTimeoutsCommand(tableId), stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Failed to process timeouts for Table {TableId}.", tableId);
                }
            }
        }
    }
}
