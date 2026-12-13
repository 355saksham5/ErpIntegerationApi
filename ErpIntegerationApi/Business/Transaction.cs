using ErpIntegerationApi.Infrastructure.Database;
using System.Data.Common;

namespace ErpIntegerationApi.Business
{
    public class Transaction : ITransaction
    {
        private readonly IDbConnectionManager _connectionManager;

        public DbTransaction? CurrentTransaction { get; private set; }

        public Transaction(IDbConnectionManager connectionManager)
        {
            _connectionManager = connectionManager;
        }

        public async Task BeginTransactionAsync()
        {
            var connection = await _connectionManager.GetConnectionAsync();

            CurrentTransaction = await connection.BeginTransactionAsync();
        }

        public async Task CommitTransactionAsync()
        {
            if (CurrentTransaction == null) return;

            await ((dynamic)CurrentTransaction).CommitAsync();
            await CurrentTransaction.DisposeAsync();
            CurrentTransaction = null;
        }

        public async Task RollbackTransactionAsync()
        {
            if (CurrentTransaction == null) return;

            await ((dynamic)CurrentTransaction).RollbackAsync();
            await CurrentTransaction.DisposeAsync();
            CurrentTransaction = null;
        }
    }
}
