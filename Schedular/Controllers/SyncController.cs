using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Schedular.Services;

namespace Schedular.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SyncController : ControllerBase
{
    private readonly ISyncService _syncService;
    public SyncController(ISyncService syncService)
    {
        _syncService = syncService;
    }

    [HttpGet("posts")]
    public async Task<IActionResult> GetPosts([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10,[FromQuery] string sortOrder = "DESC",[FromQuery] string? search = null,CancellationToken ct = default)
    {
        var posts = await _syncService.GetSyncedPostsAsync(pageNumber,pageSize,sortOrder,search,ct);
        return Ok(posts);
    }
}
