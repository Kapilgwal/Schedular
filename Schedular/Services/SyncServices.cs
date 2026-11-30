using Hangfire;
using Microsoft.Extensions.Caching.Distributed;
using Schedular.Models;
using Schedular.Repo;

namespace Schedular.Services;

public class SyncServices : ISyncService
{
    private readonly IExternalPostRepo _repo;
    private readonly IConfiguration _config;

    public SyncServices(IExternalPostRepo repo,IConfiguration config)
    {
        _repo = repo;
        _config = config;
    }


    public async Task<ApiResponse<PagedResult<ExternalPostDto>>> GetSyncedPostsAsync(int pageNumber,int pageSize,string sortOrder,string? search,CancellationToken ct = default)
    {
        var cacheKey = _config["SyncSettings:CacheKey"]!;
        var expirationMinutes = _config.GetValue<int>("SyncSettings:CacheExpirationMinutes", 30);

        var posts = await _repo.GetPagedResultAsync(pageNumber,pageSize,sortOrder,search,ct);

        return new ApiResponse<PagedResult<ExternalPostDto>>(
            Success: true,
            Message: "Posts fetched successfully.",
            data: posts
        );
    }
}