using Schedular.Models;

namespace Schedular.Repositories;

public interface IExternalUserRepo : ISyncableRepo<ExternalUserDto>
{
    Task<List<ExternalUserDto>> GetAllAsync(CancellationToken ct = default);
}

