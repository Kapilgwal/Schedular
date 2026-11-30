// Services/UsersSyncTask.cs
using Microsoft.Extensions.Caching.Distributed;
using Schedular.Models;
using Schedular.Repo;
using Schedular.Repositories;
using Schedular.Services;

public class UsersSyncTask(
    IHttpClientFactory httpClientFactory,
    IExternalUserRepo repo,
    IDistributedCache cache,
    IConfiguration config,
    ILogger<UsersSyncTask> logger)
    : BaseTableSyncTask<ExternalUserDto>(httpClientFactory, repo, cache, logger)
{
    public override string TableName => "ExternalUsers";
    public override int ExecutionOrder => 1;
    protected override string Endpoint => config["SyncSettings:UsersEndpoint"] ?? "users";
    protected override string CacheKey => config["SyncSettings:UsersCacheKey"] ?? "external_users_all";
}