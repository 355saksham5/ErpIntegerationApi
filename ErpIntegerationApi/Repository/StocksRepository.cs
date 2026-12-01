using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

internal class StocksRepository : IStocksRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public StocksRepository(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager;
    }

    public async Task<IEnumerable<Stock>> GetByProductAsync(
        Guid tenantId,
        string productId)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QueryAsync<Stock>(
            StockQueries.GetByProduct,
            new
            {
                TenantId = tenantId,
                ProductId = productId
            });
    }

    public async Task<Stock?> GetByBatchAsync(
        Guid tenantId,
        string productId,
        Guid batchId)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<Stock>(
            StockQueries.GetByBatch,
            new
            {
                TenantId = tenantId,
                ProductId = productId,
                BatchId = batchId
            });
    }

    public async Task<int> CreateAsync(
        Stock stock,
        IDbTransaction? transaction = null)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.ExecuteAsync(
            StockQueries.Create,
            stock,
            transaction);
    }

    public async Task<Stock?> GetForUpdateAsync(
        Guid tenantId,
        string productId,
        Guid batchId,
        IDbTransaction transaction)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<Stock>(
            StockQueries.GetForUpdate,
            new
            {
                TenantId = tenantId,
                ProductId = productId,
                BatchId = batchId
            },
            transaction);
    }

    public async Task<bool> UpdateQuantityAsync(
        Stock stock,
        IDbTransaction transaction)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        var affectedRows = await connection.ExecuteAsync(
            StockQueries.UpdateQuantity,
            stock,
            transaction);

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
        var connection = await _connectionManager.GetConnectionAsync();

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
            transaction);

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
        var connection = await _connectionManager.GetConnectionAsync();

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
            transaction);

        return affectedRows > 0;
    }

    public async Task<int> DeleteIfZeroAsync(
        Guid tenantId,
        string productId,
        Guid batchId,
        IDbTransaction transaction)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.ExecuteAsync(
            StockQueries.DeleteIfZero,
            new
            {
                TenantId = tenantId,
                ProductId = productId,
                BatchId = batchId
            },
            transaction);
    }
}