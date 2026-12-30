using ErpIntegerationApi.Models.External;
using ErpIntegerationApi.Models.Internal;
using System.Data;

namespace ErpIntegerationApi.Repository;

public interface ITenantUserRepository
{
    Task<PagedResponse<TenantUser>> GetAllUsersOfTenantAsync(
        Guid tenantId,
        int page,
        int pageSize,
        CancellationToken? cancellationToken);

    Task<TenantUser?> GetEntityByIdAsync(
        Guid tenantId,
        Guid id,
        IDbTransaction? transaction = null);

    Task<TenantUser?> GetByUserAsync(
        Guid tenantId,
        string userId,
        IDbTransaction? transaction = null);

    Task<TenantUser> CreateAsync(
        TenantUser tenantUser,
        IDbTransaction? transaction = null,
        CancellationToken? cancellationToken = null);

    Task<byte[]?> UpdateAsync(
        TenantUser tenantUser,
        IDbTransaction? transaction = null,
        CancellationToken? cancellationToken = null);

    Task<bool> DeleteAsync(
        Guid tenantId,
        string mobNo,
        byte[] rowVersion,
        IDbTransaction? transaction = null,
        CancellationToken? cancellationToken = null);
}
