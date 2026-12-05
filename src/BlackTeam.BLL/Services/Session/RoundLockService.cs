using BlackTeam.DAL.Abstractions.Services;

namespace BlackTeam.BLL.Services.Session;

public sealed class RoundLockService
{
    private readonly IDistributedLockService _lockService;
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);

    public RoundLockService(IDistributedLockService lockService)
    {
        _lockService = lockService;
    }

    public async Task<IAsyncDisposable> AcquireTableLockAsync(Guid tableId, CancellationToken ct = default)
    {
        var key = $"lock:table:{tableId}";
        var acquired = await _lockService.AcquireAsync(key, DefaultTimeout, ct);
        if (!acquired)
            throw new TimeoutException($"Could not acquire lock for table {tableId}.");

        return new LockReleaser(_lockService, key);
    }

    private sealed class LockReleaser : IAsyncDisposable
    {
        private readonly IDistributedLockService _lockService;
        private readonly string _key;
        private bool _released;

        public LockReleaser(IDistributedLockService lockService, string key)
        {
            _lockService = lockService;
            _key = key;
        }

        public async ValueTask DisposeAsync()
        {
            if (_released) return;
            _released = true;
            await _lockService.ReleaseAsync(_key);
        }
    }
}