using ErpIntegerationApi.Infrastructure.Authentication;
using ErpIntegerationApi.Models.Configuration;
using ErpIntegerationApi.Models.External;
using ErpIntegerationApi.Models.Internal;
using ErpIntegerationApi.Repository;
using Microsoft.Extensions.Options;

namespace ErpIntegerationApi.Business.Authentication;

public sealed class TokenService : ITokenService
{
    private readonly IAuthRepository _authRepository;
    private readonly IUserRepository _userRepository;
    private readonly ITenantUserRepository _tenantUserRepository;
    private readonly ITenantRepository _tenantRepository;

    private readonly JwtTokenGenerator _jwtTokenGenerator;
    private readonly RefreshTokenGenerator _refreshTokenGenerator;

    private readonly RefreshTokenOptions _options;

    public TokenService(
        IAuthRepository authRepository,
        IUserRepository userRepository,
        ITenantUserRepository tenantUserRepository,
        ITenantRepository tenantRepository,
        JwtTokenGenerator jwtTokenGenerator,
        RefreshTokenGenerator refreshTokenGenerator,
        IOptions<AuthenticationOptions> authenticationOptions)
    {
        _authRepository = authRepository;
        _userRepository = userRepository;
        _tenantUserRepository = tenantUserRepository;
        _tenantRepository = tenantRepository;

        _jwtTokenGenerator = jwtTokenGenerator;
        _refreshTokenGenerator = refreshTokenGenerator;

        _options = authenticationOptions.Value.RefreshToken;
    }

    public async Task<TokenPairResult> CreateSessionAsync(
        string userId,
        Guid tenantId,
        string deviceId,
        string? deviceName,
        string? platform,
        CancellationToken cancellationToken = default)
    {
        ValidateDevice(deviceId);

        var (user, tenantUser) = await GetAuthorizedMembershipAsync(
            userId,
            tenantId,
            cancellationToken);

        var now = DateTime.UtcNow;

        var absoluteExpiry = now.AddDays(_options.ExpiryDays);

        var idleExpiry = CalculateIdleExpiry(
            now,
            absoluteExpiry);

        var refreshToken = _refreshTokenGenerator.Generate();

        var deviceSession = new UserDeviceSession
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserId = user.MobNo,
            DeviceId = deviceId,
            DeviceName = NormalizeOptional(deviceName, 150),
            Platform = NormalizeOptional(platform, 30),
            RefreshTokenHash = refreshToken.Hash,
            TokenFamilyId = Guid.NewGuid(),
            CreatedAtUtc = now,
            LastSeenAtUtc = now,
            ExpiresAtUtc = absoluteExpiry,
            IdleExpiresAtUtc = idleExpiry
        };

        // Store only the refresh-token hash.
        await _authRepository.CreateDeviceSessionAsync(
            deviceSession,
            cancellationToken);

        var accessToken = _jwtTokenGenerator.Generate(
            user,
            tenantUser,
            deviceId);

        return new TokenPairResult(
            accessToken.Token,
            accessToken.ExpiresAtUtc,
            refreshToken.Token,
            idleExpiry,
            deviceId,
            tenantId);
    }

    public async Task<TokenPairResult?> RefreshSessionAsync(
        string refreshToken,
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(refreshToken) ||
            tenantId == Guid.Empty)
        {
            return null;
        }

        byte[] oldTokenHash;

        try
        {
            oldTokenHash = _refreshTokenGenerator.Hash(refreshToken);
        }
        catch (ArgumentException)
        {
            return null;
        }

        var session = await _authRepository
            .GetDeviceByRefreshTokenHashAsync(
                oldTokenHash,
                cancellationToken);

        if (session is null)
            return null;

        if (session.TenantId != tenantId)
        {
            return null;
        }

        var now = DateTime.UtcNow;

        if (session.RevokedAtUtc.HasValue ||
            session.ExpiresAtUtc <= now ||
            session.IdleExpiresAtUtc <= now)
        {
            return null;
        }

        // Revalidate user, membership and tenant on every refresh.
        var (user, tenantUser) = await GetAuthorizedMembershipAsync(
            session.UserId,
            tenantId,
            cancellationToken);

        var accessToken = _jwtTokenGenerator.Generate(
            user,
            tenantUser,
            session.DeviceId);

        var newIdleExpiry = CalculateIdleExpiry(
            now,
            session.ExpiresAtUtc);

        string responseRefreshToken;

        if (_options.RotateOnUse)
        {
            var newRefreshToken = _refreshTokenGenerator.Generate();

            var rotated = await _authRepository.RotateRefreshTokenAsync(
                session.Id,
                oldTokenHash,
                newRefreshToken.Hash,
                newIdleExpiry,
                cancellationToken);

            if (!rotated)
                return null;

            responseRefreshToken = newRefreshToken.Token;
        }
        else
        {
            var updated = await _authRepository
                .UpdateDeviceSessionActivityAsync(
                    session.Id,
                    oldTokenHash,
                    newIdleExpiry,
                    cancellationToken);

            if (!updated)
                return null;

            responseRefreshToken = refreshToken;
        }

        return new TokenPairResult(
            accessToken.Token,
            accessToken.ExpiresAtUtc,
            responseRefreshToken,
            newIdleExpiry,
            session.DeviceId,
            tenantId);
    }

    private async Task<(User User, TenantUser TenantUser)>
        GetAuthorizedMembershipAsync(
            string userId,
            Guid tenantId,
            CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(userId))
            throw new UnauthorizedAccessException("User not found.");

        if (tenantId == Guid.Empty)
            throw new UnauthorizedAccessException("Tenant is required.");

        var user = await _userRepository.GetByMobNoAsync(
            userId,
            cancellationToken);

        if (user is null)
            throw new UnauthorizedAccessException("User not found.");

        var tenantUser = await _tenantUserRepository.GetByUserAsync(
            tenantId,
            user.MobNo);

        if (tenantUser is null)
        {
            throw new UnauthorizedAccessException(
                "User does not belong to this tenant.");
        }

        var tenant = await _tenantRepository.GetByIdAsync(tenantId);

        if (tenant is null || !tenant.IsActive)
        {
            throw new UnauthorizedAccessException(
                "Tenant is not available.");
        }

        return (user, tenantUser);
    }

    private DateTime CalculateIdleExpiry(
        DateTime now,
        DateTime absoluteExpiry)
    {
        var configuredIdleExpiry = now.AddDays(
            _options.IdleExpiryDays);

        return configuredIdleExpiry < absoluteExpiry
            ? configuredIdleExpiry
            : absoluteExpiry;
    }

    private static void ValidateDevice(string deviceId)
    {
        if (string.IsNullOrWhiteSpace(deviceId) ||
            deviceId.Length > 100)
        {
            throw new ArgumentException(
                "A valid device ID is required.");
        }
    }

    private static string? NormalizeOptional(
        string? value,
        int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        value = value.Trim();

        if (value.Length > maxLength)
        {
            throw new ArgumentException(
                $"Device information cannot exceed {maxLength} characters.");
        }

        return value;
    }
}
