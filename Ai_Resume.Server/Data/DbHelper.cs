using System.Data;
using Microsoft.Data.SqlClient;
using Dapper;

public class DbHelper
{
    private readonly IConfiguration _config;
    private readonly string _connection;

    public DbHelper(IConfiguration config)
    {
        _config = config;
        _connection = _config.GetConnectionString("DefaultConnection");
    }

    public IDbConnection CreateConnection()
        => new SqlConnection(_connection);
}
