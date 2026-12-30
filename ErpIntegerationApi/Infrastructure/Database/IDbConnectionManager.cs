using System.Data.Common;

namespace ErpIntegerationApi.Infrastructure.Database;

public interface IDbConnectionManager
{
    /// <summary>
    /// Gets the connection owned by the current dependency-injection scope.
    /// The returned connection must not be disposed by the caller.
    /// </summary>
    Task<DbConnection> GetConnectionAsync(
        CancellationToken cancellationToken = default);
}
