namespace BlackTeam.DAL.Abstractions.Services;

public interface IDistributedLockService
{
    Task<bool> AcquireAsync(string resource, TimeSpan timeout, CancellationToken ct = default);
    Task ReleaseAsync(string resource, CancellationToken ct = default);
}