using Microsoft.Data.SqlClient;

namespace Schedular.Data;

public class DbConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;
    public DbConnectionFactory(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")!;
    }

    public SqlConnection CreateConnection() => new SqlConnection(_connectionString);
}