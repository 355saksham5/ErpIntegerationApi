using ErpIntegerationApi.Models.External;
using System.Data;
using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Repository;

public interface ITenantUserRepository
{
    Task<PagedResponse<TenantUser>> GetAllUsersOfTenantAsync(Guid tenantId, int page,
        int pageSize, CancellationToken? cancellationToken);

    Task<TenantUser?> GetEntityByIdAsync(Guid tenantId, Guid id);

    Task<TenantUser?> GetByUserAsync(Guid tenantId, string userId);

    Task<TenantUser> CreateAsync(TenantUser tenantUser, IDbTransaction? transaction = null);

    Task<byte[]?> UpdateAsync(TenantUser tenantUser, IDbTransaction? transaction = null);

    Task<bool> DeleteAsync(Guid tenantId, string mobNo, byte[] rowVersion, IDbTransaction? transaction = null);
}