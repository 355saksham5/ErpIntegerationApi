using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Business.Authentication;

public interface ITokenService
{
    Task<TokenPairResult> CreateSessionAsync(
        string userId,
        Guid tenantId,
        string deviceId,
        string? deviceName,
        string? platform,
        CancellationToken cancellationToken = default);

    Task<TokenPairResult?> RefreshSessionAsync(
        string refreshToken,
        Guid tenantId,
        CancellationToken cancellationToken = default);
}