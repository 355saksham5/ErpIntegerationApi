using System.Data;
using System.Data.Common;
using System.Runtime.ExceptionServices;
using ErpIntegerationApi.Infrastructure.Database;

namespace ErpIntegerationApi.Business;

/// <summary>
/// Owns the transaction lifecycle for the current dependency-injection scope.
/// The connection itself is owned by <see cref="IDbConnectionManager"/>;
/// this class owns only the transaction created on that connection.
/// </summary>
public sealed class Transaction : ITransaction
{
    private readonly IDbConnectionManager _connectionManager;
    private readonly SemaphoreSlim _lifecycleLock = new(1, 1);

    private DbTransaction? _currentTransaction;

    public DbTransaction? CurrentTransaction => _currentTransaction;

    public Transaction(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager
            ?? throw new ArgumentNullException(nameof(connectionManager));
    }

    /// <summary>
    /// Starts a transaction on the scope-owned, open connection.
    /// A second transaction cannot be started while one is active.
    /// </summary>
    public async Task BeginTransactionAsync(
        IsolationLevel isolationLevel = IsolationLevel.ReadCommitted,
        CancellationToken cancellationToken = default)
    {
        await _lifecycleLock.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (_currentTransaction is not null)
            {
                throw new InvalidOperationException(
                    "A database transaction is already active. Complete or roll it back before starting another transaction.");
            }

            var connection = await _connectionManager
                .GetConnectionAsync()
                .ConfigureAwait(false);

            if (connection.State != ConnectionState.Open)
            {
                throw new InvalidOperationException(
                    "Database connection must be open before starting a transaction.");
            }

            var transaction = await connection
                .BeginTransactionAsync(isolationLevel, cancellationToken)
                .ConfigureAwait(false);

            // Keep the transaction only after BeginTransactionAsync succeeds.
            _currentTransaction = transaction;
        }
        finally
        {
            _lifecycleLock.Release();
        }
    }

    /// <summary>
    /// Commits the active transaction. Cancellation is checked before commit;
    /// once commit starts it is allowed to finish to avoid interrupting the
    /// database's commit operation because an HTTP request was cancelled.
    /// </summary>
    public async Task CommitTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        await _lifecycleLock.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            var transaction = _currentTransaction
                ?? throw new InvalidOperationException(
                    "No active transaction is available to commit.");

            ExceptionDispatchInfo? commitFailure = null;

            try
            {
                await transaction.CommitAsync(CancellationToken.None)
                    .ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                commitFailure = ExceptionDispatchInfo.Capture(exception);

                // A failed commit may leave the transaction active. Attempt
                // rollback, but never replace the original commit exception.
                try
                {
                    await transaction.RollbackAsync(CancellationToken.None)
                        .ConfigureAwait(false);
                }
                catch
                {
                    // Preserve the commit exception. The connection/transaction
                    // will still be disposed/cleaned up below.
                }
            }

            Exception? disposalFailure = null;

            try
            {
                await DisposeTransactionAsync(transaction).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                disposalFailure = exception;
            }

            if (commitFailure is not null)
            {
                commitFailure.Throw();
            }

            if (disposalFailure is not null)
            {
                ExceptionDispatchInfo.Capture(disposalFailure).Throw();
            }
        }
        finally
        {
            _lifecycleLock.Release();
        }
    }

    /// <summary>
    /// Rolls back the active transaction. Rollback and disposal are attempted
    /// independently of request cancellation so cleanup is not abandoned.
    /// </summary>
    public async Task RollbackTransactionAsync(
        CancellationToken cancellationToken = default)
    {
        await _lifecycleLock.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            var transaction = _currentTransaction;

            if (transaction is null)
            {
                return;
            }

            ExceptionDispatchInfo? rollbackFailure = null;

            try
            {
                await transaction.RollbackAsync(CancellationToken.None)
                    .ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                rollbackFailure = ExceptionDispatchInfo.Capture(exception);
            }

            Exception? disposalFailure = null;

            try
            {
                await DisposeTransactionAsync(transaction).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                disposalFailure = exception;
            }

            if (rollbackFailure is not null)
            {
                rollbackFailure.Throw();
            }

            if (disposalFailure is not null)
            {
                ExceptionDispatchInfo.Capture(disposalFailure).Throw();
            }
        }
        finally
        {
            _lifecycleLock.Release();
        }
    }

    private async Task DisposeTransactionAsync(DbTransaction transaction)
    {
        // Clear the reference before disposal so the completed transaction
        // cannot accidentally be reused if disposal itself throws.
        if (ReferenceEquals(_currentTransaction, transaction))
        {
            _currentTransaction = null;
        }

        await transaction.DisposeAsync().ConfigureAwait(false);
    }
}
