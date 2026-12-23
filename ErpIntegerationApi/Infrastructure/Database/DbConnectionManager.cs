using System.Data;
using System.Data.Common;

namespace ErpIntegerationApi.Infrastructure.Database;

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

    public async Task<DbConnection> GetConnectionAsync()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        await _connectionLock.WaitAsync();

        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_connection is null)
            {
                _connection = await _connectionFactory.CreateConnectionAsync();
            }

            if (_connection.State != ConnectionState.Open)
            {
                await _connection.OpenAsync();
            }

            return _connection;
        }
        catch
        {
            if (_connection is not null)
            {
                await _connection.DisposeAsync();
                _connection = null;
            }

            throw;
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _connectionLock.WaitAsync();

        try
        {
            if (_disposed)
                return;

            _disposed = true;

            if (_connection is not null)
            {
                await _connection.DisposeAsync();
                _connection = null;
            }
        }
        finally
        {
            _connectionLock.Release();
            _connectionLock.Dispose();
        }
    }
}