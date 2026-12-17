namespace ErpIntegerationApi.Models.Internal;

public sealed record TokenPairResult(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    string DeviceId,
    Guid TenantId);