using Hangfire;
using Microsoft.Extensions.Caching.Distributed;
using Schedular.Models;
using Schedular.Repo;

namespace Schedular.Services;

public class InternalSyncWorker : IInternalSyncWorker
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IExternalPostRepo _repo;
    private readonly IDistributedCache _cache;
    private readonly IConfiguration _config;
    private readonly ILogger<InternalSyncWorker> _logger;
    private readonly IEnumerable<ITableSyncTask> _tasks;

    public InternalSyncWorker(
        IHttpClientFactory httpClientFactory,
        IExternalPostRepo repo,
        IDistributedCache cache,
        IConfiguration config,
        ILogger<InternalSyncWorker> logger,IEnumerable<ITableSyncTask> task)
    {
        _httpClientFactory = httpClientFactory;
        _repo = repo;
        _cache = cache;
        _config = config;
        _logger = logger;
        _tasks = task;
    }

    [DisableConcurrentExecution(timeoutInSeconds: 300)]
    [AutomaticRetry(Attempts = 3, DelaysInSeconds = new[] { 30, 60, 120 }, OnAttemptsExceeded = AttemptsExceededAction.Fail)]
    public async Task SyncFromExternalApiAsync(CancellationToken ct = default)
    {
        _logger.LogInformation("Starting multi-table sync run.");
        var orderedTasks = _tasks.OrderBy(t => t.ExecutionOrder);
        var failures = new List<Exception>();
        foreach (var task in orderedTasks)
        {
            try
            {
                int saved = await task.SyncAsync(ct);
                _logger.LogInformation("[{Table}] synced {count} new records", task.TableName, saved);
            }

            catch(Exception ex)
            {
                _logger.LogError(ex, "[{table}] sync failed", task.TableName);
                failures.Add(new Exception($"Sync failed for {task.TableName} : {ex.Message}",ex));
            }
        }

        if(failures.Count > 0)
        {
            throw new AggregateException("One or more tables failed to sync", failures);
        }
    }
}