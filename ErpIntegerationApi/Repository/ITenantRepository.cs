using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

internal interface ITenantRepository
{
    Task<IEnumerable<Tenant>> GetAllAsync();

    Task<Tenant?> GetByIdAsync(Guid tenantId);

    Task<Guid> CreateAsync(Tenant tenant, IDbTransaction? transaction = null);

    Task<bool> UpdateAsync(Tenant tenant, IDbTransaction? transaction = null);

    Task<bool> DeleteAsync(Guid tenantId, IDbTransaction? transaction = null);
}