using Schedular.Models;

namespace Schedular.Repo;
public interface IExternalPostRepo
{
    Task<int> UpsertBatchAsync(IEnumerable<ExternalPostDto> posts, CancellationToken ct = default);
    Task<HashSet<int>> GetExistingIdsAsync(CancellationToken ct = default);
    Task<int> GetMaxInternalIdAsync(CancellationToken ct = default);
    Task<PagedResult<ExternalPostDto>> GetAllAsync(int pageNumber, int pageSize, string sortOrder, string? search, CancellationToken ct = default);
}