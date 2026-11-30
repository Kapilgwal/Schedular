using System.Data;
using Microsoft.Data.SqlClient;
using Schedular.Data;
using Schedular.Models;

namespace Schedular.Repositories;

public class ExternalUserRepo : IExternalUserRepo
{
    private readonly IDbConnectionFactory _connectionFactory;

    public ExternalUserRepo(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<int> GetMaxExternalIdAsync(CancellationToken ct = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(ct);

        await using var command = new SqlCommand("dbo.usp_GetMaxExternalUserId", connection)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = 30
        };

        var result = await command.ExecuteScalarAsync(ct);
        return result is null or DBNull ? 0 : Convert.ToInt32(result);
    }

    public async Task<int> UpsertBatchAsync(List<ExternalUserDto> items, CancellationToken ct = default)
    {
        var userList = items as IReadOnlyCollection<ExternalUserDto> ?? items?.ToList();
        if (userList is null || userList.Count == 0) return 0;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);

        try
        {
            int count = 0;

            foreach (var user in userList)
            {
                await using var command = new SqlCommand("dbo.usp_UpsertExternalUser", connection, transaction)
                {
                    CommandType = CommandType.StoredProcedure,
                    CommandTimeout = 30
                };

                command.Parameters.Add("@ExternalId", SqlDbType.Int).Value = user.Id;
                command.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = user.Name;
                command.Parameters.Add("@Username", SqlDbType.NVarChar, 100).Value = user.UserName;
                command.Parameters.Add("@Email", SqlDbType.NVarChar, 200).Value = user.Email;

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
    public async Task<List<ExternalUserDto>> GetAllAsync(CancellationToken ct = default)
    {
        var result = new List<ExternalUserDto>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(ct);

        await using var command = new SqlCommand("dbo.usp_GetAllExternalUsers", connection)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = 30
        };

        await using var reader = await command.ExecuteReaderAsync(ct);

        int idOrd = reader.GetOrdinal("ExternalId");
        int nameOrd = reader.GetOrdinal("Name");
        int usernameOrd = reader.GetOrdinal("Username");
        int emailOrd = reader.GetOrdinal("Email");

        while (await reader.ReadAsync(ct))
        {
            result.Add(new ExternalUserDto(
                Id: reader.GetInt32(idOrd),
                Name: reader.GetString(nameOrd),
                UserName: reader.GetString(usernameOrd),
                Email: reader.GetString(emailOrd)
            ));
        }

        return result;
    }
}