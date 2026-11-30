using Microsoft.Extensions.Caching.Distributed;
using Schedular.Models;
using Schedular.Repo;

namespace Schedular.Services;

public class PostsSyncTask(
    IHttpClientFactory httpClientFactory,
    IExternalPostRepo repo,
    IDistributedCache cache,
    IConfiguration config,
    ILogger<PostsSyncTask> logger)
    : BaseTableSyncTask<ExternalPostDto>(httpClientFactory, repo, cache, logger)
{
    public override string TableName => "ExternalPosts";
    public override int ExecutionOrder => 2;
    protected override string Endpoint => config["SyncSettings:PostsEndpoint"] ?? "posts";
    protected override string CacheKey => config["SyncSettings:PostsCacheKey"] ?? "external_posts_all";
}