using Schedular.Models;
using System;

namespace Schedular.Services;

public interface ISyncService
{
    Task<ApiResponse<PagedResult<ExternalPostDto>>> GetSyncedPostsAsync(int pageNumber,int pageSize,string sortOrder,string? search,CancellationToken ct = default);
}