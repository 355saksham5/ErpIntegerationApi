using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;
using ErpIntegerationApi.Repository;

namespace ErpIntegerationApi.Business
{
    public class TenantService : ITenantService
    {
        private readonly ITenantRepository _tenantRepository;
        private readonly ILogger<TenantService> _logger;

        public TenantService(ITenantRepository tenantRepository, ILogger<TenantService> logger)
        {
            _tenantRepository = tenantRepository;
            _logger = logger;
        }

        //To-do: Implement Pagination and filtering in the future if needed.
        public async Task<IEnumerable<Tenant>> GetAllTenantsAsync(CancellationToken? cancellationToken)
        {
            _logger.LogInformation("Fetching all tenants.");
            return await _tenantRepository.GetAllAsync();
        }
        public async Task<Tenant?> GetTenantByIdAsync(Guid tenantId, CancellationToken? cancellationToken)
        {
            if (tenantId == Guid.Empty)
                throw new ArgumentException("Tenant ID is required.");

            _logger.LogInformation("Fetching tenant by ID.");


            var tenant = await _tenantRepository.GetByIdAsync(tenantId);

            if (tenant == null)
            {
                _logger.LogWarning("Tenant was not found.");
                return null;
            }

            return tenant;
        }

        public async Task<Guid> CreateNewTenantAsync(CreateTenantRequestDto request, CancellationToken? cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            _logger.LogInformation("Creating a new tenant.");

            var createdTenant = await _tenantRepository. CreateAsync(MapToTenant(request));

            _logger.LogInformation("Tenant created successfully.");

            return createdTenant;
        }

        public async Task<bool> DeactivateTenantAsync(Guid tenantId, CancellationToken? cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(tenantId.ToString()))
                throw new ArgumentException("Tenant ID is required.");

            _logger.LogInformation("Deactivating tenant.");

            // Marks the tenant inactive in the database
            var result = await _tenantRepository.DeleteAsync(tenantId);

            if (result) _logger.LogInformation("Tenant deleted successfully.");

            return result;
        }

        #region Private Methods

        private static Tenant MapToTenant(CreateTenantRequestDto request)
        {
            return new Tenant
            {
                Name = request.Name,
                Address = request.Address
            };
        }

        #endregion
    }
}