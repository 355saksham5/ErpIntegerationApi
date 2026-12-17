using ErpIntegerationApi.Infrastructure.Database;
using System.Data.Common;

namespace ErpIntegerationApi.Business;

public sealed class Transaction : ITransaction
{
    private readonly IDbConnectionManager _connectionManager;

    public DbTransaction? CurrentTransaction { get; private set; }

    public Transaction(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager;
    }

    public async Task BeginTransactionAsync()
    {
        if (CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "A database transaction is already active.");
        }

        var connection = await _connectionManager.GetConnectionAsync();

        CurrentTransaction = await connection.BeginTransactionAsync();
    }

    public async Task CommitTransactionAsync()
    {
        var transaction = CurrentTransaction;

        if (transaction is null)
        {
            throw new InvalidOperationException(
                "No active transaction is available to commit.");
        }

        try
        {
            await transaction.CommitAsync();
        }
        catch
        {
            // Commit failed. Attempt rollback before disposing.
            try
            {
                await transaction.RollbackAsync();
            }
            catch
            {
                // Preserve the original commit exception.
            }

            throw;
        }
        finally
        {
            await DisposeTransactionAsync(transaction);
        }
    }

    public async Task RollbackTransactionAsync()
    {
        var transaction = CurrentTransaction;

        if (transaction is null)
            return;

        try
        {
            await transaction.RollbackAsync();
        }
        finally
        {
            await DisposeTransactionAsync(transaction);
        }
    }

    private async Task DisposeTransactionAsync(
        DbTransaction transaction)
    {
        // Clear the active transaction before disposal so it cannot
        // accidentally be reused.
        if (ReferenceEquals(CurrentTransaction, transaction))
        {
            CurrentTransaction = null;
        }

        await transaction.DisposeAsync();
    }
}
