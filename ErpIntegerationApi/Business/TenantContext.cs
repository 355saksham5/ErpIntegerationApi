namespace ErpIntegerationApi.Business;

public sealed class TenantContext : ITenantContext
{
    private const string TenantIdClaimType = "tenant_id";
    private const string TenantUserIdClaimType = "tenant_user_id";

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<TenantContext> _logger;

    public TenantContext(
        IHttpContextAccessor httpContextAccessor,
        ILogger<TenantContext> logger)
    {
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    private System.Security.Claims.ClaimsPrincipal GetAuthenticatedUser()
    {
        var user = _httpContextAccessor.HttpContext?.User;

        if (user?.Identity?.IsAuthenticated != true)
        {
            _logger.LogWarning(
                "Unauthenticated request attempted to access tenant data.");

            throw new UnauthorizedAccessException(
                "User is not authenticated.");
        }

        return user;
    }

    public Guid TenantId
    {
        get
        {
            var user = GetAuthenticatedUser();
            var value = user.FindFirst(TenantIdClaimType)?.Value;

            if (!Guid.TryParse(value, out var tenantId))
            {
                _logger.LogWarning(
                    "Authenticated user has no valid tenant claim.");

                throw new UnauthorizedAccessException(
                    "Valid tenant context was not found.");
            }

            return tenantId;
        }
    }

    public Guid TenantUserId
    {
        get
        {
            var user = GetAuthenticatedUser();
            var value = user.FindFirst(TenantUserIdClaimType)?.Value;

            if (!Guid.TryParse(value, out var tenantUserId))
            {
                _logger.LogWarning(
                    "Authenticated user has no valid tenant user claim.");

                throw new UnauthorizedAccessException(
                    "Valid tenant user context was not found.");
            }

            return tenantUserId;
        }
    }
}
