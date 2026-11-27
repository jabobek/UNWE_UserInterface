using Microsoft.Data.SqlClient;

namespace bill_of_materials_backend_restapi.DbAccess;

public interface ISqlDataAccess
{
    Task<IEnumerable<T>> LoadDataAsync<T>(string sql, Func<SqlDataReader, T> map, params SqlParameter[] parameters);
    Task SaveDataAsync(string sql, params SqlParameter[] parameters);
}