using BlackTeam.DAL.Abstractions.Services;

namespace BlackTeam.DAL.Services;

internal sealed class InMemoryLockService : IDistributedLockService
{
    private sealed class LockEntry
    {
        public SemaphoreSlim Semaphore { get; } = new(1, 1);
        public int RefCount { get; set; }
    }

    private readonly Lock _sync = new();
    private readonly Dictionary<string, LockEntry> _locks = new();

    public async Task<bool> AcquireAsync(string resource, TimeSpan timeout, CancellationToken ct = default)
    {
        LockEntry entry;
        lock (_sync)
        {
            if (!_locks.TryGetValue(resource, out entry!))
            {
                entry = new LockEntry();
                _locks[resource] = entry;
            }
            entry.RefCount++;
        }

        try
        {
            var acquired = await entry.Semaphore.WaitAsync(timeout, ct);
            if (!acquired)
            {
                DecrementAndCleanup(resource, entry);
            }
            return acquired;
        }
        catch
        {
            DecrementAndCleanup(resource, entry);
            throw;
        }
    }

    public Task ReleaseAsync(string resource, CancellationToken ct = default)
    {
        LockEntry? entryToDispose = null;

        lock (_sync)
        {
            if (!_locks.TryGetValue(resource, out var entry))
                return Task.CompletedTask;

            entry.Semaphore.Release();
            entry.RefCount--;

            if (entry.RefCount == 0)
            {
                _locks.Remove(resource);
                entryToDispose = entry;
            }
        }

        entryToDispose?.Semaphore.Dispose();
        return Task.CompletedTask;
    }

    private void DecrementAndCleanup(string resource, LockEntry entry)
    {
        var shouldDispose = false;

        lock (_sync)
        {
            entry.RefCount--;
            if (entry.RefCount == 0 &&
                _locks.TryGetValue(resource, out var current) &&
                ReferenceEquals(current, entry))
            {
                _locks.Remove(resource);
                shouldDispose = true;
            }
        }

        if (shouldDispose)
            entry.Semaphore.Dispose();
    }
}