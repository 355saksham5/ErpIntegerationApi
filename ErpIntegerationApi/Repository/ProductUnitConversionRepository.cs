using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;
using System.Data;
using System.Data.Common;

namespace ErpIntegerationApi.Repository;

internal sealed class ProductUnitConversionRepository
    : IProductUnitConversionRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public ProductUnitConversionRepository(
        IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager
            ?? throw new ArgumentNullException(nameof(connectionManager));
    }

    public async Task<IEnumerable<ProductUnitConversion>> GetByProductAsync(
        Guid tenantId,
        string productId,
        IDbTransaction? transaction = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        var connection = await GetConnectionAsync(transaction);

        return await connection.QueryAsync<ProductUnitConversion>(
            ProductUnitConversionQueries.GetByProduct,
            new
            {
                TenantId = tenantId,
                ProductId = productId
            },
            transaction: transaction);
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
        ArgumentNullException.ThrowIfNull(conversion);

        var connection = await GetConnectionAsync(transaction);

        return await connection.QuerySingleAsync<Guid>(
            ProductUnitConversionQueries.Create,
            conversion,
            transaction: transaction);
    }

    public async Task<bool> UpdateAsync(
        ProductUnitConversion conversion,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(conversion);

        var connection = await GetConnectionAsync(transaction);

        var affectedRows = await connection.ExecuteAsync(
            ProductUnitConversionQueries.Update,
            conversion,
            transaction: transaction);

        return affectedRows > 0;
    }

    public async Task<bool> DeleteAsync(
        Guid tenantId,
        string productId,
        Guid id,
        IDbTransaction? transaction = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        var connection = await GetConnectionAsync(transaction);

        var affectedRows = await connection.ExecuteAsync(
            ProductUnitConversionQueries.Delete,
            new
            {
                TenantId = tenantId,
                ProductId = productId,
                Id = id
            },
            transaction: transaction);

        return affectedRows > 0;
    }

    /// <summary>
    /// Uses the connection that owns the supplied transaction.
    /// The repository borrows transaction-owned resources and never
    /// opens, closes or disposes them. Without a transaction, the
    /// scoped connection manager supplies the connection.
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
