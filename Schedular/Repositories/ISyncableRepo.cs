namespace Schedular.Repositories;

public interface ISyncableRepo<TDto>
{
    Task<int> GetMaxExternalIdAsync(CancellationToken ct = default);
    Task<int> UpsertBatchAsync(List<TDto> items, CancellationToken ct = default);
}
