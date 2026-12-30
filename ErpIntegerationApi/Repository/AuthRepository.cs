using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Repository;

internal sealed class AuthRepository : IAuthRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public AuthRepository(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager;
    }

    // OTP operations

    public async Task CreateOtpAsync(
        OtpRequestRecord otp,
        CancellationToken cancellationToken = default)
    {
        var connection = await _connectionManager.GetConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            AuthQueries.CreateOtp,
            otp,
            cancellationToken: cancellationToken);

        await connection.ExecuteAsync(command);
    }

    public async Task<OtpRequestRecord?> GetLatestOtpAsync(
        Guid tenantId,
        string mobNo,
        CancellationToken cancellationToken = default)
    {
        var connection = await _connectionManager.GetConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            AuthQueries.GetLatestOtp,
            new
            {
                TenantId = tenantId,
                MobNo = mobNo
            },
            cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<OtpRequestRecord>(
            command);
    }

    public async Task<int> CountRecentOtpRequestsAsync(
        Guid tenantId,
        string mobNo,
        DateTime sinceUtc,
        CancellationToken cancellationToken = default)
    {
        var connection = await _connectionManager.GetConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            AuthQueries.CountRecentOtpRequests,
            new
            {
                TenantId = tenantId,
                MobNo = mobNo,
                SinceUtc = sinceUtc
            },
            cancellationToken: cancellationToken);

        return await connection.ExecuteScalarAsync<int>(command);
    }

    public async Task<bool> MarkOtpSentAsync(
        Guid otpId,
        CancellationToken cancellationToken = default)
    {
        var connection = await _connectionManager.GetConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            AuthQueries.MarkOtpSent,
            new { Id = otpId },
            cancellationToken: cancellationToken);

        return await connection.ExecuteAsync(command) == 1;
    }

    public async Task<bool> MarkOtpFailedAsync(
        Guid otpId,
        CancellationToken cancellationToken = default)
    {
        var connection = await _connectionManager.GetConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            AuthQueries.MarkOtpFailed,
            new { Id = otpId },
            cancellationToken: cancellationToken);

        return await connection.ExecuteAsync(command) == 1;
    }

    public async Task<bool> IncrementOtpAttemptAsync(
        Guid otpId,
        CancellationToken cancellationToken = default)
    {
        var connection = await _connectionManager.GetConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            AuthQueries.IncrementOtpAttempt,
            new { Id = otpId },
            cancellationToken: cancellationToken);

        return await connection.ExecuteAsync(command) == 1;
    }

    public async Task<bool> ConsumeOtpAsync(
        Guid otpId,
        CancellationToken cancellationToken = default)
    {
        var connection = await _connectionManager.GetConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            AuthQueries.ConsumeOtp,
            new { Id = otpId },
            cancellationToken: cancellationToken);

        return await connection.ExecuteAsync(command) == 1;
    }

    public async Task<DateTime?> GetLastOtpCreatedAtAsync(
        Guid tenantId,
        string mobNo,
        CancellationToken cancellationToken = default)
    {
        var connection = await _connectionManager.GetConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            AuthQueries.GetLastOtpCreatedAt,
            new
            {
                TenantId = tenantId,
                MobNo = mobNo
            },
            cancellationToken: cancellationToken);

        return await connection.ExecuteScalarAsync<DateTime?>(command);
    }

    // Device session operations

    public async Task CreateDeviceSessionAsync(
        UserDeviceSession session,
        CancellationToken cancellationToken = default)
    {
        var connection = await _connectionManager.GetConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            AuthQueries.CreateDeviceSession,
            session,
            cancellationToken: cancellationToken);

        await connection.ExecuteAsync(command);
    }

    public async Task<UserDeviceSession?> GetDeviceByRefreshTokenHashAsync(
        byte[] refreshTokenHash,
        CancellationToken cancellationToken = default)
    {
        var connection = await _connectionManager.GetConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            AuthQueries.GetDeviceByRefreshTokenHash,
            new { RefreshTokenHash = refreshTokenHash },
            cancellationToken: cancellationToken);

        return await connection.QuerySingleOrDefaultAsync<UserDeviceSession>(
            command);
    }

    public async Task<bool> RotateRefreshTokenAsync(
        Guid id,
        byte[] oldRefreshTokenHash,
        byte[] newRefreshTokenHash,
        DateTime newIdleExpiresAtUtc,
        CancellationToken cancellationToken = default)
    {
        var connection = await _connectionManager.GetConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            AuthQueries.RotateRefreshToken,
            new
            {
                Id = id,
                OldRefreshTokenHash = oldRefreshTokenHash,
                NewRefreshTokenHash = newRefreshTokenHash,
                NewIdleExpiresAtUtc = newIdleExpiresAtUtc
            },
            cancellationToken: cancellationToken);

        return await connection.ExecuteAsync(command) == 1;
    }

    public async Task<bool> RevokeDeviceSessionAsync(
        Guid tenantId,
        string userId,
        string deviceId,
        CancellationToken cancellationToken = default)
    {
        var connection = await _connectionManager.GetConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            AuthQueries.RevokeDeviceSession,
            new
            {
                TenantId = tenantId,
                UserId = userId,
                DeviceId = deviceId
            },
            cancellationToken: cancellationToken);

        return await connection.ExecuteAsync(command) > 0;
    }

    public async Task<IReadOnlyList<UserDeviceSession>> GetUserDevicesAsync(
        Guid tenantId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var connection = await _connectionManager.GetConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            AuthQueries.GetUserDevices,
            new
            {
                TenantId = tenantId,
                UserId = userId
            },
            cancellationToken: cancellationToken);

        var result = await connection.QueryAsync<UserDeviceSession>(command);

        return result.AsList();
    }


    public async Task<bool> UpdateDeviceSessionActivityAsync(
        Guid id,
        byte[] refreshTokenHash,
        DateTime newIdleExpiresAtUtc,
        CancellationToken cancellationToken = default)
    {
        var connection = await _connectionManager.GetConnectionAsync(cancellationToken);

        var command = new CommandDefinition(
            AuthQueries.UpdateDeviceSessionActivity,
            new
            {
                Id = id,
                RefreshTokenHash = refreshTokenHash,
                NewIdleExpiresAtUtc = newIdleExpiresAtUtc
            },
            cancellationToken: cancellationToken);

        return await connection.ExecuteAsync(command) == 1;
    }

}
