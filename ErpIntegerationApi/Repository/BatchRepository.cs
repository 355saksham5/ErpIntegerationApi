using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

internal class BatchRepository : IBatchRepository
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
        var connection = await _connectionManager.GetConnectionAsync();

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
        var connection = await _connectionManager.GetConnectionAsync();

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
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<byte[]>(
            BatchQueries.Update,
            batch,
            transaction: transaction);
    }
}
