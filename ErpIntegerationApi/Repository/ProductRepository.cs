using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

internal class ProductRepository : IProductRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public ProductRepository(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager
            ?? throw new ArgumentNullException(nameof(connectionManager));
    }

    public async Task<IEnumerable<Product>> GetAllAsync(Guid tenantId)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QueryAsync<Product>(
            ProductQueries.GetAll,
            new { TenantId = tenantId });
    }

    public async Task<Product?> GetByIdAsync(
        Guid tenantId,
        string productId,
        IDbTransaction? transaction = null)
    {
        var connection = await GetConnectionAsync(transaction);

        return await connection.QueryFirstOrDefaultAsync<Product>(
            ProductQueries.GetById,
            new
            {
                TenantId = tenantId,
                ProductId = productId
            },
            transaction: transaction);
    }

    public async Task<int> CreateAsync(
        Product product,
        IDbTransaction? transaction = null)
    {
        var connection = await GetConnectionAsync(transaction);

        return await connection.ExecuteAsync(
            ProductQueries.Create,
            product,
            transaction: transaction);
    }

    public async Task<bool> UpdateAsync(
        Product product,
        IDbTransaction? transaction = null)
    {
        var connection = await GetConnectionAsync(transaction);

        var affectedRows = await connection.ExecuteAsync(
            ProductQueries.Update,
            product,
            transaction: transaction);

        return affectedRows > 0;
    }

    public async Task<bool> DeleteAsync(
        Guid tenantId,
        string productId,
        byte[] rowVersion,
        IDbTransaction? transaction = null)
    {
        var connection = await GetConnectionAsync(transaction);

        var affectedRows = await connection.ExecuteAsync(
            ProductQueries.Delete,
            new
            {
                TenantId = tenantId,
                ProductId = productId,
                RowVersion = rowVersion
            },
            transaction: transaction);

        return affectedRows > 0;
    }

    private async Task<IDbConnection> GetConnectionAsync(
        IDbTransaction? transaction = null)
    {
        if (transaction is not null)
        {
            return transaction.Connection
                ?? throw new InvalidOperationException(
                    "The supplied database transaction is not associated with an open connection.");
        }

        return await _connectionManager.GetConnectionAsync();
    }
}
