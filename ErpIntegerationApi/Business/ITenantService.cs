using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;

namespace ErpIntegerationApi.Business;

public interface ITenantService
{
    Task<IEnumerable<Tenant>> GetAllTenantsAsync( CancellationToken? cancellationToken);
    Task<Tenant?> GetTenantByIdAsync(Guid tenantId, CancellationToken? cancellationToken);
    Task<Guid> CreateNewTenantAsync(CreateTenantRequestDto request, CancellationToken? cancellationToken);
    Task<bool> DeactivateTenantAsync(Guid tenantId, CancellationToken? cancellationToken);
}