
using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Repository;

public interface IAuthRepository
{
    // OTP operations

    Task CreateOtpAsync(
        OtpRequestRecord otp,
        CancellationToken cancellationToken = default);

    Task<OtpRequestRecord?> GetLatestOtpAsync(
        Guid tenantId,
        string mobNo,
        CancellationToken cancellationToken = default);

    Task<int> CountRecentOtpRequestsAsync(
        Guid tenantId,
        string mobNo,
        DateTime sinceUtc,
        CancellationToken cancellationToken = default);

    Task<DateTime?> GetLastOtpCreatedAtAsync(
        Guid tenantId,
        string mobNo,
        CancellationToken cancellationToken = default);

    Task<bool> MarkOtpSentAsync(
        Guid otpId,
        CancellationToken cancellationToken = default);

    Task<bool> MarkOtpFailedAsync(
        Guid otpId,
        CancellationToken cancellationToken = default);

    Task<bool> IncrementOtpAttemptAsync(
        Guid otpId,
        CancellationToken cancellationToken = default);

    Task<bool> ConsumeOtpAsync(
        Guid otpId,
        CancellationToken cancellationToken = default);

    // Device session operations

    Task CreateDeviceSessionAsync(
        UserDeviceSession session,
        CancellationToken cancellationToken = default);

    Task<UserDeviceSession?> GetDeviceByRefreshTokenHashAsync(
        byte[] refreshTokenHash,
        CancellationToken cancellationToken = default);

    Task<bool> RotateRefreshTokenAsync(
        Guid id,
        byte[] oldRefreshTokenHash,
        byte[] newRefreshTokenHash,
        DateTime newIdleExpiresAtUtc,
        CancellationToken cancellationToken = default);

    Task<bool> RevokeDeviceSessionAsync(
        Guid tenantId,
        string userId,
        string deviceId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<UserDeviceSession>> GetUserDevicesAsync(
        Guid tenantId,
        string userId,
        CancellationToken cancellationToken = default);
    Task<bool> UpdateDeviceSessionActivityAsync(
        Guid id,
        byte[] refreshTokenHash,
        DateTime newIdleExpiresAtUtc,
        CancellationToken cancellationToken = default);
}
