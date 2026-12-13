using ErpIntegerationApi.Business;
using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ErpIntegerationApi.Controllers
{
    [ApiController]
    [Route("api/v1/[controller]")]
    [Authorize]
    [Produces("application/json")]
    [ProducesErrorResponseType(typeof(ProblemDetails))]
    public sealed class TenantController : ControllerBase
    {
        private readonly ITenantContext _tenantContext;
        private readonly ITenantService _tenantService;
        private readonly ITenantUserService _tenantUserService;
        private readonly ILogger<TenantController> _logger;

        public TenantController(ITenantContext tenantContext, ITenantService tenantService,
            ITenantUserService tenantUserService, ILogger<TenantController> logger)
        {
            _tenantContext = tenantContext;
            _tenantService = tenantService;
            _tenantUserService = tenantUserService;
            _logger = logger;
        }

        /// <summary>
        /// Retrieves all tenants.
        /// </summary>
        [HttpGet("all")]
        [ProducesResponseType(typeof(IEnumerable<Tenant>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<Tenant>>> GetAllTenantAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Fetching all tenants.");
            var tenants = await _tenantService.GetAllTenantsAsync(cancellationToken);

            return Ok(tenants);
        }

        /// <summary>
        /// Retrieves a tenant by ID.
        /// </summary>
        [HttpGet("tenantInfo")]
        [ProducesResponseType(typeof(Tenant), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<Tenant>> GetTenantByIdAsync(CancellationToken cancellationToken)
        {
            var id = _tenantContext.TenantId;
            _logger.LogInformation($"Fetching tenant with ID: {id}");
            var tenant = await _tenantService.GetTenantByIdAsync(id, cancellationToken);

            if (tenant is null)
                return NotFound(new { message = "Tenant not found." });

            return Ok(tenant);
        }

        /// <summary>
        /// Create a new tenant.
        /// </summary>
        [HttpPost]
        [ProducesResponseType(typeof(Tenant), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<Tenant>> CreateNewTenantAsync([FromBody] CreateTenantRequestDto request,
            CancellationToken cancellationToken)
        {
            var tenantId = await _tenantService.CreateNewTenantAsync(request, cancellationToken);
            _logger.LogInformation($"Tenant created with ID: {tenantId}");
            return Created($"/api/v1/tenant/{tenantId}", null);
        }

        /// <summary>
        /// Deactivate a tenant.
        /// </summary>
        [HttpPatch("deactivate")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> DeactivateTenantAsync(CancellationToken cancellationToken)
        {
            var id = _tenantContext.TenantId;
            _logger.LogInformation($"Deactivating tenant with ID: {id}");
            var tenant = await _tenantService.GetTenantByIdAsync(id, cancellationToken);

            if (tenant is null)
                return NotFound(new { message = "Tenant not found." });

            await _tenantService.DeactivateTenantAsync(id, cancellationToken);
            return NoContent();
        }

        /// <summary>
        /// Retrieves all users of a tenant.
        /// </summary>
        [HttpGet("user/all")]
        [ProducesResponseType(typeof(IEnumerable<TenantUser>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IEnumerable<User>>> GetAllUsersOfTenantAsync( int page, int pageSize,
            CancellationToken cancellationToken)
        {
            _logger.LogInformation("Fetching all users of the tenant.");
            var tenantUsers = await _tenantUserService.GetAllUsersOfTenantAsync(
                _tenantContext.TenantId, page, pageSize, cancellationToken);

            return Ok(tenantUsers);
        }

        /// <summary>
        /// Create a new tenant User.
        /// </summary>
        [HttpPost("user")]
        [ProducesResponseType(typeof(Tenant), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<Tenant>> CreateNewTenantUserAsync([FromBody] CreateTenantUserRequestDto request,
            CancellationToken cancellationToken)
        {
            _logger.LogInformation("Creating a new user for the tenant.");
            request.TenantId = _tenantContext.TenantId;
            var tenantUser = await _tenantUserService.CreateNewTenantUserAsync(request, cancellationToken);
            _logger.LogInformation($"Tenant user created with ID: {tenantUser.UserId}");
            return Created($"/api/v1/tenant/{tenantUser.TenantId}", tenantUser);
        }

        /// <summary>
        /// Update tenant User.
        /// </summary>
        [HttpPatch("user/{mobNo}")]
        [ProducesResponseType(typeof(Tenant), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<ActionResult<Tenant>> UpdateTenantUserAsync(string mobNo, [FromBody] UpdateTenantUserRequestDto request,
            CancellationToken cancellationToken)
        {
            var id = _tenantContext.TenantId;
            var isSuccess = await _tenantUserService.UpdateTenantUserAsync(mobNo, id, request, cancellationToken);
            _logger.LogInformation($"Tenant user updated with Mobile Number: {mobNo}");

            if(isSuccess)
                return Ok();

            return Problem(
                title: "Internal Server Error",
                detail: "An unexpected error occurred while updating the tenant user.",
                statusCode: StatusCodes.Status500InternalServerError);
        }

        /// <summary>
        /// Deactivate a tenant user.
        /// </summary>
        [HttpPatch("deactivate")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<ActionResult> DeactivateTenantUserAsync(string mobileNumber, byte[] rowVersion,
            CancellationToken cancellationToken)
        {
            var id = _tenantContext.TenantId;
            _logger.LogInformation($"Deactivating tenant user with (Mobile Number, id):" +
                                   $" {{MobileNumber: {id}, TenantId: {_tenantContext.TenantId}}}");

            await _tenantUserService.DeactivateTenantUserAsync(mobileNumber, id, rowVersion, cancellationToken);
            return NoContent();
        }

    }
}
