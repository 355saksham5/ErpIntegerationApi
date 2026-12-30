using Microsoft.Data.SqlClient;

namespace ErpIntegerationApi.Infrastructure.Database;

public interface IDbConnectionFactory
{
    /// <summary>
    /// Creates a new, unopened SQL connection.
    /// The caller (DbConnectionManager) owns opening and disposing it.
    /// </summary>
    Task<SqlConnection> CreateConnectionAsync(
        CancellationToken cancellationToken = default);
}
