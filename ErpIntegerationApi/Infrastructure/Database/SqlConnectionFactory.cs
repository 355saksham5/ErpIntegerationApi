using Microsoft.Data.SqlClient;

namespace ErpIntegerationApi.Infrastructure.Database;

internal sealed class SqlConnectionFactory : IDbConnectionFactory
{
    private readonly IConfiguration _configuration;

    public SqlConnectionFactory(IConfiguration configuration)
    {
        _configuration = configuration
            ?? throw new ArgumentNullException(nameof(configuration));
    }

    /// <summary>
    /// Creates an unopened SQL connection.
    /// Opening and disposal are owned by DbConnectionManager.
    /// </summary>
    public Task<SqlConnection> CreateConnectionAsync(
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var connectionString =
            _configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "The 'DefaultConnection' connection string is not configured.");
        }

        // Do not open the connection here. DbConnectionManager owns
        // opening, reuse and disposal of the scoped connection.
        return Task.FromResult(new SqlConnection(connectionString));
    }
}
