using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;
using System.Data;
using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Repository;

internal class TenantUserRepository : ITenantUserRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public TenantUserRepository(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager;
    }

    public async Task<PagedResponse<TenantUser>> GetAllUsersOfTenantAsync(Guid tenantId, int page, int pageSize, CancellationToken? cancellationToken)
    {
        var connection = await _connectionManager.GetConnectionAsync();
        var offset = (long)(page - 1) * pageSize;

        var command = new CommandDefinition(
            TenantUserQueries.GetAll,
            new
            {
                TenantId = tenantId,
                Offset = offset,
                PageSize = pageSize
            },
            cancellationToken: cancellationToken ?? CancellationToken.None
        );

        await using var result = await connection.QueryMultipleAsync(command);

        var totalCount = await result.ReadSingleAsync<long>();

        var users = await result.ReadAsync<TenantUser>();

        return new PagedResponse<TenantUser>
        {
            Items = users,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = (long)Math.Ceiling(
                (double)totalCount / pageSize)
        };

    }

    public async Task<TenantUser?> GetEntityByIdAsync(Guid tenantId, Guid id)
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

    public async Task<TenantUser?> GetByUserAsync(Guid tenantId, string userId)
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

    public async Task<TenantUser> CreateAsync(TenantUser tenantUser, IDbTransaction? transaction = null)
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

    public async Task<byte[]?> UpdateAsync(TenantUser tenantUser, IDbTransaction? transaction = null)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<byte[]>(
            TenantUserQueries.Update,
            tenantUser,
            transaction);
    }

    public async Task<bool> DeleteAsync(Guid tenantId, string mobNo, byte[] rowVersion,
        IDbTransaction? transaction = null)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        var affectedRows = await connection.ExecuteAsync(
            TenantUserQueries.Delete,
            new
            {
                TenantId = tenantId,
                UserId = mobNo,
                RowVersion = rowVersion
            },
            transaction);

        return affectedRows > 0;
    }
}