using System.Data;
using System.Data.Common;

namespace ErpIntegerationApi.Infrastructure.Database
{
    public class DbConnectionManager : IDbConnectionManager, IAsyncDisposable
    {
        #region Fields

        private readonly IDbConnectionFactory _connectionFactory;
        private DbConnection? _connection;

        #endregion

        #region Constructor

        public DbConnectionManager(IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }

        #endregion

        #region Connection Management

        public async Task<DbConnection> GetConnectionAsync()
        {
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

        #endregion

        #region Disposal

        public async ValueTask DisposeAsync()
        {
            if (_connection is not null)
            {
                await _connection.DisposeAsync();
                _connection = null;
            }
        }

        #endregion
    }
}
