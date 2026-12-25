using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

internal class ProductUnitConversionRepository : IProductUnitConversionRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public ProductUnitConversionRepository(
        IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager;
    }

    public async Task<IEnumerable<ProductUnitConversion>> GetByProductAsync(
        Guid tenantId,
        string productId,
        IDbTransaction? transaction = null)
    {
        var connection = transaction?.Connection
            ?? await _connectionManager.GetConnectionAsync();

        return await connection.QueryAsync<ProductUnitConversion>(
            ProductUnitConversionQueries.GetByProduct,
            new
            {
                TenantId = tenantId,
                ProductId = productId
            },
            transaction);
    }

    public async Task<ProductUnitConversion?> GetByIdAsync(
        Guid tenantId,
        Guid id)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QueryFirstOrDefaultAsync<ProductUnitConversion>(
            ProductUnitConversionQueries.GetById,
            new
            {
                TenantId = tenantId,
                Id = id
            });
    }

    public async Task<Guid> CreateAsync(
        ProductUnitConversion conversion,
        IDbTransaction? transaction = null)
    {
        var connection = transaction?.Connection
            ?? await _connectionManager.GetConnectionAsync();

        return await connection.QuerySingleAsync<Guid>(
            ProductUnitConversionQueries.Create,
            conversion,
            transaction);
    }

    public async Task<bool> UpdateAsync(
        ProductUnitConversion conversion,
        IDbTransaction? transaction = null)
    {
        var connection = transaction?.Connection
            ?? await _connectionManager.GetConnectionAsync();

        var affectedRows = await connection.ExecuteAsync(
            ProductUnitConversionQueries.Update,
            conversion,
            transaction);

        return affectedRows > 0;
    }

    public async Task<bool> DeleteAsync(
        Guid tenantId,
        string productId,
        Guid id,
        IDbTransaction? transaction = null)
    {
        var connection = transaction?.Connection
            ?? await _connectionManager.GetConnectionAsync();

        var affectedRows = await connection.ExecuteAsync(
            ProductUnitConversionQueries.Delete,
            new
            {
                TenantId = tenantId,
                ProductId = productId,
                Id = id
            },
            transaction);

        return affectedRows > 0;
    }
}
