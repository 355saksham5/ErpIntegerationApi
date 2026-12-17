using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;
using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Business;


public interface ITenantUserService
{
    public Task<PagedResponse<TenantUser>> GetAllUsersOfTenantAsync(Guid tenantId, int page, int pageSize,
        CancellationToken? cancellationToken);
    public Task<TenantUser> CreateNewTenantUserAsync(CreateTenantUserRequestDto request, CancellationToken? cancellationToken);
    public Task<bool> UpdateTenantUserAsync(string mobNo, Guid tenantId, UpdateTenantUserRequestDto request,
        CancellationToken? cancellationToken);
    public Task<bool> DeactivateTenantUserAsync(string mobNo, Guid tenantId, byte[] rowVersion,
        CancellationToken? cancellationToken);
}