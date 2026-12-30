using System.Data;
using System.Data.Common;

namespace ErpIntegerationApi.Infrastructure.Database;

/// <summary>
/// Owns one database connection for the lifetime of the current DI scope.
/// Repositories borrow this connection and must not close or dispose it.
/// A transaction created on this connection can therefore be shared by all
/// repositories participating in the same unit of work.
/// </summary>
public sealed class DbConnectionManager : IDbConnectionManager, IAsyncDisposable
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly SemaphoreSlim _connectionLock = new(1, 1);

    private DbConnection? _connection;
    private bool _disposed;

    public DbConnectionManager(IDbConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory
            ?? throw new ArgumentNullException(nameof(connectionFactory));
    }

    /// <summary>
    /// Returns the scope-owned connection and ensures that it is open.
    /// The caller must not close or dispose the returned connection.
    /// </summary>
    public async Task<DbConnection> GetConnectionAsync(
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        await _connectionLock.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            cancellationToken.ThrowIfCancellationRequested();

            if (_connection is null || _connection.State == ConnectionState.Broken)
            {
                await DisposeConnectionAsync().ConfigureAwait(false);

                cancellationToken.ThrowIfCancellationRequested();
                _connection = await _connectionFactory
                    .CreateConnectionAsync()
                    .ConfigureAwait(false);

                if (_connection is null)
                {
                    throw new InvalidOperationException(
                        "The database connection factory returned a null connection.");
                }
            }

            if (_connection.State != ConnectionState.Open)
            {
                await _connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            }

            cancellationToken.ThrowIfCancellationRequested();
            return _connection;
        }
        catch
        {
            // A failed open or creation must not leave an unusable connection
            // cached for the next request. Cleanup must not hide the original error.
            try
            {
                await DisposeConnectionAsync().ConfigureAwait(false);
            }
            catch
            {
                // Preserve the connection creation/opening/cancellation exception.
            }

            throw;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    /// <summary>
    /// Disposes the connection owned by this manager. The semaphore is
    /// intentionally retained so queued callers can acquire it and observe
    /// the disposed state without racing a semaphore disposal.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        await _connectionLock.WaitAsync().ConfigureAwait(false);

        try
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            await DisposeConnectionAsync().ConfigureAwait(false);
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    private async ValueTask DisposeConnectionAsync()
    {
        var connection = _connection;
        _connection = null;

        if (connection is not null)
        {
            await connection.DisposeAsync().ConfigureAwait(false);
        }
    }
}