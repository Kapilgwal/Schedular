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

    public InternalSyncWorker(
        IHttpClientFactory httpClientFactory,
        IExternalPostRepo repo,
        IDistributedCache cache,
        IConfiguration config,
        ILogger<InternalSyncWorker> logger)
    {
        _httpClientFactory = httpClientFactory;
        _repo = repo;
        _cache = cache;
        _config = config;
        _logger = logger;
    }

    [DisableConcurrentExecution(timeoutInSeconds: 300)]
    [AutomaticRetry(Attempts = 3, DelaysInSeconds = new[] { 30, 60, 120 }, OnAttemptsExceeded = AttemptsExceededAction.Fail)]
    public async Task SyncFromExternalApiAsync(CancellationToken ct = default)
    {
        var endpoint = _config["SyncSettings:Endpoint"] ?? "posts";
        var cacheKey = _config["SyncSettings:CacheKey"]!;

        var lastSyncedId = await _repo.GetMaxInternalIdAsync(ct);
        var requestUrl = $"{endpoint}?_start={lastSyncedId}";

        _logger.LogInformation("Starting sync from endpoint: {RequestUrl}", requestUrl);

        var client = _httpClientFactory.CreateClient("OpenSourceApi");
        var posts = await client.GetFromJsonAsync<List<ExternalPostDto>>(requestUrl, ct) ?? [];

        if (posts.Count == 0)
        {
            _logger.LogInformation("Already up to date at ExternalId {LastId}. No new posts to sync.", lastSyncedId);
            return;
        }

        int savedCount = await _repo.UpsertBatchAsync(posts, ct);

        try
        {
            await _cache.RemoveAsync(cacheKey, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis unavailable. Could not invalidate cache key {CacheKey}.", cacheKey);
        }

        _logger.LogInformation("Sync completed. {Count} new records saved to SQL Server.", savedCount);
    }
}