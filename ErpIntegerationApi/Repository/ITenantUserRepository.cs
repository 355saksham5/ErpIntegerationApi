using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

internal interface ITenantUserRepository
{
    Task<IEnumerable<TenantUser>> GetAllAsync(Guid tenantId);

    Task<TenantUser?> GetByIdAsync(Guid tenantId, Guid id);

    Task<TenantUser?> GetByUserAsync(Guid tenantId, string userId);

    Task<TenantUser> CreateAsync(TenantUser tenantUser, IDbTransaction? transaction = null);

    Task<byte[]?> UpdateAsync(TenantUser tenantUser, IDbTransaction? transaction = null);

    Task<bool> DeleteAsync(Guid tenantId, Guid id, byte[] rowVersion, IDbTransaction? transaction = null);
}