using BlackTeam.DAL.Abstractions.Services;
using System.Collections.Concurrent;

namespace BlackTeam.DAL.Services;

internal sealed class InMemoryLockService : IDistributedLockService
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Locks = new();

    public async Task<bool> AcquireAsync(string resource, TimeSpan timeout, CancellationToken ct = default)
    {
        var semaphore = Locks.GetOrAdd(resource, _ => new SemaphoreSlim(1, 1));
        return await semaphore.WaitAsync(timeout, ct);
    }

    public Task ReleaseAsync(string resource, CancellationToken ct = default)
    {
        if (Locks.TryGetValue(resource, out var semaphore))
        {
            semaphore.Release();
        }
        return Task.CompletedTask;
    }
}