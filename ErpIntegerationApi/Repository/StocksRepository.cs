using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;
using System.Data;
using System.Data.Common;

namespace ErpIntegerationApi.Repository;

internal sealed class StocksRepository : IStocksRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public StocksRepository(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager
            ?? throw new ArgumentNullException(nameof(connectionManager));
    }

    public async Task<IEnumerable<Stock>> GetByProductAsync(
        Guid tenantId,
        string productId,
        IDbTransaction? transaction = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        var connection = await GetConnectionAsync(transaction);

        return await connection.QueryAsync<Stock>(
            StockQueries.GetByProduct,
            new
            {
                TenantId = tenantId,
                ProductId = productId
            },
            transaction: transaction);
    }

    public async Task<Stock?> GetByBatchAsync(
        Guid tenantId,
        string productId,
        Guid batchId,
        IDbTransaction? transaction = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        var connection = await GetConnectionAsync(transaction);

        return await connection.QuerySingleOrDefaultAsync<Stock>(
            StockQueries.GetByBatch,
            new
            {
                TenantId = tenantId,
                ProductId = productId,
                BatchId = batchId
            },
            transaction: transaction);
    }

    public async Task<int> CreateAsync(
        Stock stock,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(stock);

        var connection = await GetConnectionAsync(transaction);

        return await connection.ExecuteAsync(
            StockQueries.Create,
            stock,
            transaction: transaction);
    }

    public async Task<Stock?> GetForUpdateAsync(
        Guid tenantId,
        string productId,
        Guid batchId,
        IDbTransaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        var connection = await GetConnectionAsync(transaction);

        return await connection.QuerySingleOrDefaultAsync<Stock>(
            StockQueries.GetForUpdate,
            new
            {
                TenantId = tenantId,
                ProductId = productId,
                BatchId = batchId
            },
            transaction: transaction);
    }

    public async Task<bool> UpdateQuantityAsync(
        Stock stock,
        IDbTransaction transaction)
    {
        ArgumentNullException.ThrowIfNull(stock);
        ArgumentNullException.ThrowIfNull(transaction);

        var connection = await GetConnectionAsync(transaction);

        var affectedRows = await connection.ExecuteAsync(
            StockQueries.UpdateQuantity,
            stock,
            transaction: transaction);

        return affectedRows > 0;
    }

    public async Task<bool> DeductQuantityAsync(
        Guid tenantId,
        string productId,
        Guid batchId,
        decimal quantity,
        byte[] rowVersion,
        IDbTransaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);
        ArgumentNullException.ThrowIfNull(rowVersion);

        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "Quantity must be greater than zero.");
        }

        var connection = await GetConnectionAsync(transaction);

        var affectedRows = await connection.ExecuteAsync(
            StockQueries.DeductQuantity,
            new
            {
                TenantId = tenantId,
                ProductId = productId,
                BatchId = batchId,
                Quantity = quantity,
                RowVersion = rowVersion
            },
            transaction: transaction);

        return affectedRows > 0;
    }

    public async Task<bool> AddQuantityAsync(
        Guid tenantId,
        string productId,
        Guid batchId,
        decimal quantity,
        byte[] rowVersion,
        IDbTransaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);
        ArgumentNullException.ThrowIfNull(rowVersion);

        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "Quantity must be greater than zero.");
        }

        var connection = await GetConnectionAsync(transaction);

        var affectedRows = await connection.ExecuteAsync(
            StockQueries.AddQuantity,
            new
            {
                TenantId = tenantId,
                ProductId = productId,
                BatchId = batchId,
                Quantity = quantity,
                RowVersion = rowVersion
            },
            transaction: transaction);

        return affectedRows > 0;
    }

    public async Task<int> DeleteIfZeroAsync(
        Guid tenantId,
        string productId,
        Guid batchId,
        IDbTransaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        var connection = await GetConnectionAsync(transaction);

        return await connection.ExecuteAsync(
            StockQueries.DeleteIfZero,
            new
            {
                TenantId = tenantId,
                ProductId = productId,
                BatchId = batchId
            },
            transaction: transaction);
    }

    /// <summary>
    /// Reuses the connection that owns the supplied transaction.
    /// The repository borrows transaction-owned resources and never
    /// opens, closes or disposes them.
    /// </summary>
    private async Task<DbConnection> GetConnectionAsync(
        IDbTransaction? transaction)
    {
        if (transaction is null)
        {
            return await _connectionManager.GetConnectionAsync();
        }

        if (transaction.Connection is not DbConnection connection)
        {
            throw new InvalidOperationException(
                "The supplied transaction is not associated with an active database connection.");
        }

        if (connection.State != ConnectionState.Open)
        {
            throw new InvalidOperationException(
                "The connection associated with the supplied transaction is not open.");
        }

        return connection;
    }
}
