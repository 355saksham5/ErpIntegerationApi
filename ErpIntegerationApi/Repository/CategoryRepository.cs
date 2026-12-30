using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;
using System.Data;
using System.Data.Common;

namespace ErpIntegerationApi.Repository;

internal sealed class CategoryRepository : ICategoryRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public CategoryRepository(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager
            ?? throw new ArgumentNullException(nameof(connectionManager));
    }

    public async Task<IEnumerable<Category>> GetAllAsync(
        Guid tenantId,
        IDbTransaction? transaction = null)
    {
        var connection = await GetConnectionAsync(transaction);

        return await connection.QueryAsync<Category>(
            CategoryQueries.GetAll,
            new { TenantId = tenantId },
            transaction: transaction);
    }

    public async Task<Category?> GetByNameAsync(
        Guid tenantId,
        string categoryName,
        IDbTransaction? transaction = null)
    {
        if (string.IsNullOrWhiteSpace(categoryName))
        {
            throw new ArgumentException(
                "Category name is required.",
                nameof(categoryName));
        }

        var connection = await GetConnectionAsync(transaction);

        return await connection.QueryFirstOrDefaultAsync<Category>(
            CategoryQueries.GetByName,
            new
            {
                TenantId = tenantId,
                CategoryName = categoryName.Trim()
            },
            transaction: transaction);
    }

    public async Task<int> CreateAsync(
        Category category,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(category);

        var connection = await GetConnectionAsync(transaction);

        return await connection.ExecuteAsync(
            CategoryQueries.Create,
            category,
            transaction: transaction);
    }

    public async Task<bool> UpdateAsync(
        Category category,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(category);

        var connection = await GetConnectionAsync(transaction);

        var affectedRows = await connection.ExecuteAsync(
            CategoryQueries.Update,
            category,
            transaction: transaction);

        return affectedRows > 0;
    }

    public async Task<bool> DeleteAsync(
        Guid tenantId,
        string categoryName,
        byte[] rowVersion,
        IDbTransaction? transaction = null)
    {
        if (string.IsNullOrWhiteSpace(categoryName))
        {
            throw new ArgumentException(
                "Category name is required.",
                nameof(categoryName));
        }

        ArgumentNullException.ThrowIfNull(rowVersion);

        if (rowVersion.Length == 0)
        {
            throw new ArgumentException(
                "Row version is required.",
                nameof(rowVersion));
        }

        var connection = await GetConnectionAsync(transaction);

        var affectedRows = await connection.ExecuteAsync(
            CategoryQueries.Delete,
            new
            {
                TenantId = tenantId,
                CategoryName = categoryName.Trim(),
                RowVersion = rowVersion
            },
            transaction: transaction);

        return affectedRows > 0;
    }

    public async Task<bool> IncrementProductCountAsync(
        Guid tenantId,
        Guid categoryId,
        IDbTransaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        var connection = await GetConnectionAsync(transaction);

        var affectedRows = await connection.ExecuteAsync(
            CategoryQueries.IncrementProductCount,
            new
            {
                TenantId = tenantId,
                CategoryId = categoryId
            },
            transaction: transaction);

        return affectedRows > 0;
    }

    public async Task<bool> DecrementProductCountAsync(
        Guid tenantId,
        Guid categoryId,
        IDbTransaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        var connection = await GetConnectionAsync(transaction);

        var affectedRows = await connection.ExecuteAsync(
            CategoryQueries.DecrementProductCount,
            new
            {
                TenantId = tenantId,
                CategoryId = categoryId
            },
            transaction: transaction);

        return affectedRows > 0;
    }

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
