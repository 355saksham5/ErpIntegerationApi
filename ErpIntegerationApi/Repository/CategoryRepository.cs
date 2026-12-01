using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

internal class CategoryRepository : ICategoryRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public CategoryRepository(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager;
    }

    public async Task<IEnumerable<Category>> GetAllAsync(Guid tenantId)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QueryAsync<Category>(
            CategoryQueries.GetAll,
            new { TenantId = tenantId });
    }

    public async Task<Category?> GetByIdAsync(Guid tenantId, Guid categoryId)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QueryFirstOrDefaultAsync<Category>(
            CategoryQueries.GetById,
            new
            {
                TenantId = tenantId,
                CategoryId = categoryId
            });
    }

    public async Task<int> CreateAsync(Category category, IDbTransaction? transaction = null)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.ExecuteAsync(CategoryQueries.Create, category,
            transaction);
    }

    public async Task<bool> UpdateAsync(
        Category category,
        IDbTransaction? transaction = null)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        var affectedRows = await connection.ExecuteAsync(
            CategoryQueries.Update,
            category,
            transaction);

        return affectedRows > 0;
    }

    public async Task<bool> DeleteAsync(
        Guid tenantId,
        Guid categoryId,
        byte[] rowVersion,
        IDbTransaction? transaction = null)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        var affectedRows = await connection.ExecuteAsync(
            CategoryQueries.Delete,
            new
            {
                TenantId = tenantId,
                CategoryId = categoryId,
                RowVersion = rowVersion
            },
            transaction);

        return affectedRows > 0;
    }

    public async Task<bool> IncrementProductCountAsync(
        Guid tenantId,
        Guid categoryId,
        IDbTransaction transaction)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        var affectedRows = await connection.ExecuteAsync(
            CategoryQueries.IncrementProductCount,
            new
            {
                TenantId = tenantId,
                CategoryId = categoryId
            },
            transaction);

        return affectedRows > 0;
    }

    public async Task<bool> DecrementProductCountAsync(
        Guid tenantId,
        Guid categoryId,
        IDbTransaction transaction)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        var affectedRows = await connection.ExecuteAsync(
            CategoryQueries.DecrementProductCount,
            new
            {
                TenantId = tenantId,
                CategoryId = categoryId
            },
            transaction);

        return affectedRows > 0;
    }
}