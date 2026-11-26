using Microsoft.Data.SqlClient;

namespace ErpIntegerationApi.Infrastructure.Database
{
    public interface IDbConnectionFactory
    {
        Task<SqlConnection> CreateConnectionAsync();
    }
}
