using System.Data;
using System.Data.Common;
using ErpIntegerationApi.Infrastructure.Database;

namespace ErpIntegerationApi.Business;

public sealed class Transaction : ITransaction
{
    private readonly IDbConnectionManager _connectionManager;

    public DbTransaction? CurrentTransaction { get; private set; }

    public Transaction(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager
            ?? throw new ArgumentNullException(nameof(connectionManager));
    }

    /// <summary>
    /// Starts a database transaction on the shared request connection.
    /// </summary>
    public async Task BeginTransactionAsync(
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default)
    {
        if (CurrentTransaction is not null)
        {
            throw new InvalidOperationException(
                "A database transaction is already active.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var connection = await _connectionManager.GetConnectionAsync();

        if (connection.State != ConnectionState.Open)
        {
            throw new InvalidOperationException(
                "Database connection must be open before starting a transaction.");
        }

        var transaction = await connection.BeginTransactionAsync(
            isolationLevel,
            cancellationToken);

        CurrentTransaction = transaction;
    }

    /// <summary>
    /// Commits the active transaction.
    /// Once commit begins, it is allowed to finish independently
    /// of HTTP request cancellation to avoid interrupting commit.
    /// </summary>
    public async Task CommitTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        var transaction = CurrentTransaction;

        if (transaction is null)
        {
            throw new InvalidOperationException(
                "No active transaction is available to commit.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            await transaction.CommitAsync(CancellationToken.None);
        }
        catch
        {
            // A failed commit must trigger a rollback attempt.
            try
            {
                await transaction.RollbackAsync(CancellationToken.None);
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

    /// <summary>
    /// Rolls back the active transaction.
    /// Rollback is not cancelled when the HTTP request is cancelled.
    /// </summary>
    public async Task RollbackTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        var transaction = CurrentTransaction;

        if (transaction is null)
        {
            return;
        }

        try
        {
            await transaction.RollbackAsync(CancellationToken.None);
        }
        finally
        {
            await DisposeTransactionAsync(transaction);
        }
    }

    private async Task DisposeTransactionAsync(
        DbTransaction transaction)
    {
        if (ReferenceEquals(CurrentTransaction, transaction))
        {
            CurrentTransaction = null;
        }

        await transaction.DisposeAsync();
    }
}
