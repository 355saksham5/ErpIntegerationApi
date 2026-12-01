using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

internal class TenantUserRepository : ITenantUserRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public TenantUserRepository(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager;
    }

    public async Task<IEnumerable<TenantUser>> GetAllAsync(Guid tenantId)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QueryAsync<TenantUser>(
            TenantUserQueries.GetAll,
            new { TenantId = tenantId });
    }

    public async Task<TenantUser?> GetByIdAsync(Guid tenantId, Guid id)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<TenantUser>(
            TenantUserQueries.GetById,
            new
            {
                TenantId = tenantId,
                Id = id
            });
    }

    public async Task<TenantUser?> GetByUserAsync(
        Guid tenantId,
        string userId)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<TenantUser>(
            TenantUserQueries.GetByUser,
            new
            {
                TenantId = tenantId,
                UserId = userId
            });
    }

    public async Task<TenantUser> CreateAsync(
        TenantUser tenantUser,
        IDbTransaction? transaction = null)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        var generatedValues = await connection.QuerySingleAsync<TenantUser>(
            TenantUserQueries.Create,
            tenantUser,
            transaction);

        tenantUser.Id = generatedValues.Id;
        tenantUser.RowVersion = generatedValues.RowVersion;

        return tenantUser;
    }

    public async Task<byte[]?> UpdateAsync(
        TenantUser tenantUser,
        IDbTransaction? transaction = null)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<byte[]>(
            TenantUserQueries.Update,
            tenantUser,
            transaction);
    }

    public async Task<bool> DeleteAsync(
        Guid tenantId,
        Guid id,
        byte[] rowVersion,
        IDbTransaction? transaction = null)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        var affectedRows = await connection.ExecuteAsync(
            TenantUserQueries.Delete,
            new
            {
                TenantId = tenantId,
                Id = id,
                RowVersion = rowVersion
            },
            transaction);

        return affectedRows > 0;
    }
}