namespace Schedular.Services;

public interface IInternalSyncWorker
{
    Task SyncFromExternalApiAsync(CancellationToken ct = default);
}
