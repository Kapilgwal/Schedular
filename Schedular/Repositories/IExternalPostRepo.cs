using Schedular.Models;
using Schedular.Repositories;

namespace Schedular.Repo;
public interface IExternalPostRepo : ISyncableRepo<ExternalPostDto>
{
    Task<PagedResult<ExternalPostDto>> GetPagedResultAsync(int pageNumber, int pageSize, string sortOrder, string? search, CancellationToken ct = default);
    //Task<List<ExternalPostDto>> GetAllAsync(CancellationToken ct = default);
}