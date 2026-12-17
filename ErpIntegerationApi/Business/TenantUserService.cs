using AutoMapper;
using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;
using ErpIntegerationApi.Models.Internal;
using ErpIntegerationApi.Repository;

namespace ErpIntegerationApi.Business;

public class TenantUserService : ITenantUserService
{
    private readonly IMapper _mapper;
    private readonly ITenantUserRepository _tenantUserRepository;
    private readonly ILogger<TenantUserService> _logger;

    public TenantUserService(ITenantUserRepository tenantUserRepository, ILogger<TenantUserService> logger,
        IMapper mapper)
    {
        _tenantUserRepository = tenantUserRepository;
        _logger = logger;
        _mapper = mapper;
    }

    public async Task<PagedResponse<TenantUser>> GetAllUsersOfTenantAsync(Guid tenantId, int page, int pageSize,
        CancellationToken? cancellationToken)
    {
        _logger.LogInformation("Fetching tenant users. TenantId: {TenantId}, Page: {Page}, PageSize: {PageSize}",
            tenantId, page, pageSize);

        return await _tenantUserRepository.GetAllUsersOfTenantAsync(tenantId, page, 
            pageSize, cancellationToken);
    }

    public async Task<TenantUser> CreateNewTenantUserAsync(CreateTenantUserRequestDto request,
        CancellationToken? cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        _logger.LogInformation("Creating a new tenant user.");

        var createdTenantUser = await _tenantUserRepository.CreateAsync(_mapper.Map<TenantUser>(request));

        _logger.LogInformation("Tenant user created successfully.");

        return createdTenantUser;
    }

    public async Task<bool> UpdateTenantUserAsync(string mobNo, Guid tenantId, UpdateTenantUserRequestDto request,
        CancellationToken? cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(mobNo))
            throw new ArgumentException("Mobile number is required.");

        if (string.IsNullOrWhiteSpace(tenantId.ToString()))
            throw new ArgumentException("Tenant ID is required.");

        var tenantUser = _mapper.Map<TenantUser>(request);
        tenantUser.UserId = mobNo;
        tenantUser.TenantId = tenantId;

        _logger.LogInformation("Updating user details.");

        await _tenantUserRepository.UpdateAsync(tenantUser);

        _logger.LogInformation("User updated successfully.");

        return true;
    }

    public async Task<bool> DeactivateTenantUserAsync(string mobNo, Guid tenantId,
        byte[] rowVersion, CancellationToken? cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(mobNo))
            throw new ArgumentException("Mobile number is required.");

        _logger.LogInformation("Deactivating tenant user.");

        var result = await _tenantUserRepository.DeleteAsync(tenantId, mobNo, rowVersion);

        if (result) _logger.LogInformation("User deleted successfully.");

        return result;
    }
}