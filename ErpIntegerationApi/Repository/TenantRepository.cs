using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

internal class TenantRepository : ITenantRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public TenantRepository(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager;
    }

    public async Task<IEnumerable<Tenant>> GetAllAsync()
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QueryAsync<Tenant>(
            TenantQueries.GetAll);
    }

    public async Task<Tenant?> GetByIdAsync(Guid tenantId)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<Tenant>(
            TenantQueries.GetById,
            new { TenantId = tenantId });
    }

    public async Task<Guid> CreateAsync(
        Tenant tenant,
        IDbTransaction? transaction = null)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QuerySingleAsync<Guid>(
            TenantQueries.Create,
            tenant,
            transaction);
    }

    public async Task<bool> UpdateAsync(
        Tenant tenant,
        IDbTransaction? transaction = null)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        var affectedRows = await connection.ExecuteAsync(
            TenantQueries.Update,
            tenant,
            transaction);

        return affectedRows > 0;
    }

    public async Task<bool> DeleteAsync(
        Guid tenantId,
        IDbTransaction? transaction = null)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        var affectedRows = await connection.ExecuteAsync(
            TenantQueries.Delete,
            new { TenantId = tenantId },
            transaction);

        return affectedRows > 0;
    }
}