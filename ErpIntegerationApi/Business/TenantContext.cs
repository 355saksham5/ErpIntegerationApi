namespace ErpIntegerationApi.Business;

public sealed class TenantContext : ITenantContext
{
    private const string TenantIdClaimType = "tenant_id";

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<TenantContext> _logger;

    public TenantContext(IHttpContextAccessor httpContextAccessor, ILogger<TenantContext> logger)
    {
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    public Guid TenantId
    {
        get
        {
            var httpContext = _httpContextAccessor.HttpContext;

            if (httpContext == null)
            {
                _logger.LogWarning(
                    "Tenant context requested outside an HTTP request.");

                throw new UnauthorizedAccessException(
                    "Tenant context is not available.");
            }

            var user = httpContext.User;

            if (user.Identity?.IsAuthenticated != true)
            {
                _logger.LogWarning(
                    "Unauthenticated request attempted to access tenant data.");

                throw new UnauthorizedAccessException(
                    "User is not authenticated.");
            }

            var tenantIdValue = user.FindFirst(TenantIdClaimType)?.Value;

            if (!Guid.TryParse(tenantIdValue, out var tenantId))
            {
                _logger.LogWarning(
                    "Authenticated user has no valid tenant claim.");

                throw new UnauthorizedAccessException(
                    "Valid tenant context was not found.");
            }

            return tenantId;
        }
    }
}