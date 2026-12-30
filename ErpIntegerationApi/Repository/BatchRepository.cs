using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;
using System.Data;
using System.Data.Common;

namespace ErpIntegerationApi.Repository;

internal sealed class BatchRepository : IBatchRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public BatchRepository(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager
            ?? throw new ArgumentNullException(nameof(connectionManager));
    }

    public async Task<IEnumerable<Batch>> GetAllAsync(Guid tenantId)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QueryAsync<Batch>(
            BatchQueries.GetAll,
            new { TenantId = tenantId });
    }

    public async Task<IEnumerable<Batch>> GetByProductAsync(
        Guid tenantId,
        string productId,
        IDbTransaction? transaction = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        var connection = await GetConnectionAsync(transaction);

        return await connection.QueryAsync<Batch>(
            BatchQueries.GetByProduct,
            new
            {
                TenantId = tenantId,
                ProductId = productId
            },
            transaction: transaction);
    }

    public async Task<Batch?> GetByIdAsync(
        Guid tenantId,
        Guid batchId)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QueryFirstOrDefaultAsync<Batch>(
            BatchQueries.GetById,
            new
            {
                TenantId = tenantId,
                BatchId = batchId
            });
    }

    public async Task<Batch> CreateAsync(
        Batch batch,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(batch);

        var connection = await GetConnectionAsync(transaction);

        var generatedValues = await connection.QuerySingleAsync<Batch>(
            BatchQueries.Create,
            batch,
            transaction: transaction);

        batch.BatchId = generatedValues.BatchId;
        batch.RowVersion = generatedValues.RowVersion;

        return batch;
    }

    public async Task<byte[]?> UpdateAsync(
        Batch batch,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(batch);

        var connection = await GetConnectionAsync(transaction);

        return await connection.QuerySingleOrDefaultAsync<byte[]>(
            BatchQueries.Update,
            batch,
            transaction: transaction);
    }

    /// <summary>
    /// Uses the connection that owns the supplied transaction.
    /// The repository never opens or disposes a caller-owned connection
    /// or transaction. Without a transaction, the scoped connection
    /// manager supplies the connection.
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
