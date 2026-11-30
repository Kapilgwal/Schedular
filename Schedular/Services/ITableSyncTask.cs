namespace Schedular.Services;

public interface ITableSyncTask
{
    string TableName { get; }
    int ExecutionOrder { get; }
    Task<int> SyncAsync(CancellationToken ct = default);
}
