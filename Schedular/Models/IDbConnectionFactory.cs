using Microsoft.Data.SqlClient;
using System;

public interface IDbConnectionFactory
{
	SqlConnection CreateConnection();
}
