using Microsoft.Data.SqlClient;
using Schedular.Models;
using System.Data;

namespace Schedular.Repo;

public class ExternalPostRepo : IExternalPostRepo
{
    private readonly IDbConnectionFactory _connectionFactory;

    public ExternalPostRepo(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<int> UpsertBatchAsync(IEnumerable<ExternalPostDto> posts, CancellationToken ct)
    {
        int count = 0;
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(ct);

        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);

        try
        {
            await using var command = new SqlCommand("dbo.usp_UpsertExternalPost", connection, transaction)
            {
                CommandType = CommandType.StoredProcedure,
                CommandTimeout = 30
            };

            var pId = command.Parameters.Add("@ExternalId", SqlDbType.Int);
            var pUserId = command.Parameters.Add("@UserId", SqlDbType.Int);
            var pTitle = command.Parameters.Add("@Title", SqlDbType.NVarChar, 250);
            var pBody = command.Parameters.Add("@Body", SqlDbType.NVarChar, -1);

            foreach (var post in posts)
            {
                pId.Value = post.Id;
                pUserId.Value = post.UserId;
                pTitle.Value = post.Title;
                pBody.Value = post.Body;

                await command.ExecuteNonQueryAsync(ct);
                count++;
            }

            await transaction.CommitAsync(ct);
            return count;
        }

        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<PagedResult<ExternalPostDto>> GetAllAsync(int pageNumber, int pageSize, string sortOrder, string? search, CancellationToken ct = default)
    {
        var items = new List<ExternalPostDto>();
        int totalCount = 0;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(ct);

        await using var command = new SqlCommand("dbo.usp_GetPagedExternalPosts", connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        command.Parameters.Add("@PageNumber", SqlDbType.Int).Value = pageNumber;
        command.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;
        command.Parameters.Add("@SortOrder", SqlDbType.NVarChar, 4).Value =
            sortOrder.Equals("ASC", StringComparison.OrdinalIgnoreCase) ? "ASC" : "DESC";
        command.Parameters.Add("@Search", SqlDbType.NVarChar, 250).Value =
            string.IsNullOrWhiteSpace(search) ? DBNull.Value : search.Trim();

        await using var reader = await command.ExecuteReaderAsync(ct);

        // 1. Read total count
        if (await reader.ReadAsync(ct))
        {
            totalCount = reader.GetInt32(0);
        }

        // 2. Move to the paged rows result set
        if (await reader.NextResultAsync(ct))
        {
            int idOrd = reader.GetOrdinal("ExternalId");
            int userIdOrd = reader.GetOrdinal("UserId");
            int titleOrd = reader.GetOrdinal("Title");
            int bodyOrd = reader.GetOrdinal("Body");

            while (await reader.ReadAsync(ct))
            {
                items.Add(new ExternalPostDto(
                    Id: reader.GetInt32(idOrd),
                    UserId: reader.GetInt32(userIdOrd),
                    Title: reader.GetString(titleOrd),
                    Body: reader.GetString(bodyOrd)
                ));
            }
        }

        return new PagedResult<ExternalPostDto>(
            items: items,
            TotalCount: totalCount,
            PageNumber: pageNumber,
            PageSize: pageSize
        );
    }

    public async Task<HashSet<int>> GetExistingIdsAsync(CancellationToken ct = default)
    {
        var ids = new HashSet<int>();
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(ct);

        await using var command = new SqlCommand("dbo.usp_GetExistingExternalPostIds", connection)
        {
            CommandType = CommandType.StoredProcedure
        };

        await using var reader = await command.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync())
        {
            ids.Add(reader.GetInt32(0));
        }

        return ids;
    }

    public async Task<int> GetMaxInternalIdAsync(CancellationToken ct = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(ct);

        await using var command = new SqlCommand("dbo.usp_GetExistingExternalPostIds", connection)
        {
            CommandType = CommandType.StoredProcedure
        };
        int id = 0;
        await using var reader = await command.ExecuteReaderAsync(ct);
        if (await reader.ReadAsync())
        {
            id = reader.GetInt32(reader.GetOrdinal("ExternalId"));
        }

        return id;

    }
}