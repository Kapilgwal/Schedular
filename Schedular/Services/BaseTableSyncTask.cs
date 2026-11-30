using Microsoft.Extensions.Caching.Distributed;
using Schedular.Repositories;

namespace Schedular.Services;

public abstract class BaseTableSyncTask<TDto> : ITableSyncTask
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ISyncableRepo<TDto> _repo;
    private readonly IDistributedCache _cache;
    private readonly ILogger _logger;

    protected BaseTableSyncTask(
        IHttpClientFactory httpClientFactory,
        ISyncableRepo<TDto> repo,
        IDistributedCache cache,
        ILogger logger)
    {
        _httpClientFactory = httpClientFactory;
        _repo = repo;
        _cache = cache;
        _logger = logger;
    }

    public abstract string TableName { get; }
    public abstract int ExecutionOrder { get; }
    protected abstract string Endpoint { get; }
    protected abstract string CacheKey { get; }

    public async Task<int> SyncAsync(CancellationToken ct = default)
    {
        var lastSyncedId = await _repo.GetMaxExternalIdAsync(ct);
        var requestUrl = $"{Endpoint}?_start={lastSyncedId}";

        _logger.LogInformation("[{Table}] Fetching delta from: {RequestUrl}", TableName, requestUrl);

        var client = _httpClientFactory.CreateClient("OpenSourceApi");
        var items = await client.GetFromJsonAsync<List<TDto>>(requestUrl, ct) ?? [];

        if (items.Count == 0)
        {
            _logger.LogInformation("[{Table}] Already up to date at ID {LastId}.", TableName, lastSyncedId);
            return 0;
        }

        int savedCount = await _repo.UpsertBatchAsync(items, ct);

        try
        {
            await _cache.RemoveAsync(CacheKey, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "[{Table}] Redis unavailable. Could not invalidate key {CacheKey}.", TableName, CacheKey);
        }

        return savedCount;
    }
}