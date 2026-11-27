using Microsoft.Data.SqlClient;

namespace bill_of_materials_backend_restapi.DbAccess;

public class SqlDataAccess : ISqlDataAccess
{
    private readonly IConfiguration _config;

    public SqlDataAccess(IConfiguration config)
    {
        _config = config;
    }

    public async Task<IEnumerable<T>> LoadDataAsync<T>(
        string sql,
        Func<SqlDataReader, T> map,
        params SqlParameter[] parameters)
    {
        var results = new List<T>();
        string connectionString = _config.GetConnectionString("DefaultConnection")!;

        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand(sql, connection);
        if (parameters.Length > 0)
        {
            command.Parameters.AddRange(parameters);
        }

        await connection.OpenAsync();
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            results.Add(map(reader));
        }

        return results;
    }

    public async Task SaveDataAsync(string sql, params SqlParameter[] parameters)
    {
        string connectionString = _config.GetConnectionString("DefaultConnection")!;

        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand(sql, connection);
        if (parameters.Length > 0)
        {
            command.Parameters.AddRange(parameters);
        }

        await connection.OpenAsync();
        await command.ExecuteNonQueryAsync();
    }
}