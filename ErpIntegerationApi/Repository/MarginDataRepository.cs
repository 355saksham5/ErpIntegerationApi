using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

internal class MarginDataRepository : IMarginDataRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public MarginDataRepository(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager
            ?? throw new ArgumentNullException(nameof(connectionManager));
    }

    public async Task<MarginData?> GetByProductAsync(
        Guid tenantId,
        string productId,
        IDbTransaction? transaction = null)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<MarginData>(
            MarginQueries.GetByProduct,
            new
            {
                TenantId = tenantId,
                ProductId = productId
            },
            transaction: transaction);
    }

    public async Task<MarginData?> GetByIdAsync(Guid id)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<MarginData>(
            MarginQueries.GetById,
            new { Id = id });
    }

    public async Task<MarginData> CreateAsync(
        MarginData margin,
        IDbTransaction? transaction = null)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        var generatedValues = await connection.QuerySingleAsync<MarginData>(
            MarginQueries.Create,
            margin,
            transaction: transaction);

        margin.Id = generatedValues.Id;
        margin.RowVersion = generatedValues.RowVersion;

        return margin;
    }

    public async Task<byte[]?> UpdateAsync(
        MarginData margin,
        IDbTransaction? transaction = null)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<byte[]>(
            MarginQueries.Update,
            margin,
            transaction: transaction);
    }

    public async Task<bool> DeleteAsync(
        Guid tenantId,
        string productId,
        Guid id,
        byte[] rowVersion,
        IDbTransaction? transaction = null)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        var affectedRows = await connection.ExecuteAsync(
            MarginQueries.Delete,
            new
            {
                TenantId = tenantId,
                ProductId = productId,
                Id = id,
                RowVersion = rowVersion
            },
            transaction: transaction);

        return affectedRows > 0;
    }
}
