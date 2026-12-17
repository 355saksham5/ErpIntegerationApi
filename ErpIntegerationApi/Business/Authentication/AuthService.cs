using ErpIntegerationApi.Models.External;
using ErpIntegerationApi.Models.Internal;
using ErpIntegerationApi.Repository;

namespace ErpIntegerationApi.Business.Authentication;

public sealed class AuthService : IAuthService
{
    private readonly IOtpService _otpService;
    private readonly ITokenService _tokenService;
    private readonly IUserRepository _userRepository;
    private readonly ITenantUserRepository _tenantUserRepository;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IOtpService otpService,
        ITokenService tokenService,
        IUserRepository userRepository,
        ITenantUserRepository tenantUserRepository,
        ILogger<AuthService> logger)
    {
        _otpService = otpService;
        _tokenService = tokenService;
        _userRepository = userRepository;
        _tenantUserRepository = tenantUserRepository;
        _logger = logger;
    }

    public async Task RequestOtpAsync(
        Guid tenantId,
        string mobileNumber,
        CancellationToken cancellationToken = default)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant is required.");

        mobileNumber = NormalizeMobileNumber(mobileNumber);

        await _otpService.RequestOtpAsync(
            tenantId,
            mobileNumber,
            cancellationToken);
    }

    public async Task<TokenPairResult?> VerifyOtpAndLoginAsync(
        Guid tenantId,
        string mobileNumber,
        string name,
        string otp,
        string deviceId,
        string? deviceName,
        string? platform,
        CancellationToken cancellationToken = default)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant is required.");

        mobileNumber = NormalizeMobileNumber(mobileNumber);

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required.");

        name = name.Trim();

        if (name.Length > 150)
            throw new ArgumentException("Name cannot exceed 150 characters.");

        if (string.IsNullOrWhiteSpace(deviceId))
            throw new ArgumentException("Device ID is required.");

        // 1. Verify OTP against the selected tenant.
        var isOtpValid = await _otpService.VerifyOtpAsync(
            tenantId,
            mobileNumber,
            otp,
            cancellationToken);

        if (!isOtpValid)
            return null;

        // 2. Create or retrieve the global user.
        // Existing user details are preserved by UserRepository.
        var user = await _userRepository.GetOrCreateAsync(
            new User
            {
                MobNo = mobileNumber,
                Name = name
            },
            cancellationToken);

        // 3. Check membership in the selected tenant.
        var tenantUser = await _tenantUserRepository.GetByUserAsync(
            tenantId,
            user.MobNo);

        // 4. Create Customer membership only when one does not exist.
        // Existing Admin/Retailer/Salesman roles are never overwritten.
        if (tenantUser is null)
        {
            try
            {
                tenantUser = await _tenantUserRepository.CreateAsync(
                    new TenantUser
                    {
                        TenantId = tenantId,
                        UserId = user.MobNo,
                        UserType = UserTypeEnum.Customer,
                        TotalCreditAmount = 0,
                        ShouldBePromoted = false
                    });
            }
            catch (Exception exception)
            {
                // Another concurrent request may have created the membership.
                // Re-fetch it before deciding whether this operation failed.
                tenantUser = await _tenantUserRepository.GetByUserAsync(
                    tenantId,
                    user.MobNo);

                if (tenantUser is null)
                {
                    _logger.LogError(
                        exception,
                        "Could not create tenant membership. TenantId: {TenantId}, UserId: {UserId}",
                        tenantId,
                        user.MobNo);

                    throw;
                }
            }
        }

        // 5. Create a tenant-specific device session and issue tokens.
        return await _tokenService.CreateSessionAsync(
            user.MobNo,
            tenantId,
            deviceId,
            deviceName,
            platform,
            cancellationToken);
    }

    private static string NormalizeMobileNumber(string mobileNumber)
    {
        if (string.IsNullOrWhiteSpace(mobileNumber))
            throw new ArgumentException("Mobile number is required.");

        var normalized = mobileNumber.Trim()
            .Replace(" ", "")
            .Replace("-", "");

        var digits = normalized.StartsWith("+")
            ? normalized[1..]
            : normalized;

        if (digits.Length is < 10 or > 15 ||
            !digits.All(char.IsDigit))
        {
            throw new ArgumentException("Invalid mobile number.");
        }

        return normalized;
    }
}
