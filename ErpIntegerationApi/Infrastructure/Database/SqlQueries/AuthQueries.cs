
namespace ErpIntegerationApi.Infrastructure.Database.SqlQueries;

internal static class AuthQueries
{
    // ---------------- OTP ----------------

    public const string CreateOtp = """
        INSERT INTO dbo.OtpRequests
        (
            Id,
            TenantId,
            MobNo,
            CodeHash,
            CodeSalt,
            Channel,
            ExpiresAtUtc,
            Attempts,
            MaxAttempts,
            DeliveryStatus
        )
        VALUES
        (
            @Id,
            @TenantId,
            @MobNo,
            @CodeHash,
            @CodeSalt,
            @Channel,
            @ExpiresAtUtc,
            @Attempts,
            @MaxAttempts,
            @DeliveryStatus
        );
        """;

    public const string GetLatestOtp = """
        SELECT TOP (1)
            Id,
            TenantId,
            MobNo,
            CodeHash,
            CodeSalt,
            Channel,
            CreatedAtUtc,
            ExpiresAtUtc,
            Attempts,
            MaxAttempts,
            ConsumedAtUtc,
            DeliveryStatus
        FROM dbo.OtpRequests
        WHERE TenantId = @TenantId
          AND MobNo = @MobNo
          AND ConsumedAtUtc IS NULL
          AND ExpiresAtUtc > SYSUTCDATETIME()
          AND Attempts < MaxAttempts
          AND DeliveryStatus = 'Sent'
        ORDER BY CreatedAtUtc DESC;
        """;

    public const string CountRecentOtpRequests = """
        SELECT COUNT(1)
        FROM dbo.OtpRequests
        WHERE TenantId = @TenantId
          AND MobNo = @MobNo
          AND CreatedAtUtc >= @SinceUtc;
        """;

    public const string GetLastOtpCreatedAt = """
        SELECT MAX(CreatedAtUtc)
        FROM dbo.OtpRequests
        WHERE TenantId = @TenantId
          AND MobNo = @MobNo;
        """;

    public const string MarkOtpSent = """
        UPDATE dbo.OtpRequests
        SET DeliveryStatus = 'Sent'
        WHERE Id = @Id
          AND DeliveryStatus = 'Pending';
        """;

    public const string MarkOtpFailed = """
        UPDATE dbo.OtpRequests
        SET DeliveryStatus = 'Failed'
        WHERE Id = @Id
          AND DeliveryStatus = 'Pending';
        """;

    public const string IncrementOtpAttempt = """
        UPDATE dbo.OtpRequests
        SET Attempts = Attempts + 1
        WHERE Id = @Id
          AND ConsumedAtUtc IS NULL
          AND ExpiresAtUtc > SYSUTCDATETIME()
          AND Attempts < MaxAttempts
          AND DeliveryStatus = 'Sent';
        """;

    public const string ConsumeOtp = """
        UPDATE dbo.OtpRequests
        SET ConsumedAtUtc = SYSUTCDATETIME()
        WHERE Id = @Id
          AND ConsumedAtUtc IS NULL
          AND ExpiresAtUtc > SYSUTCDATETIME()
          AND Attempts < MaxAttempts
          AND DeliveryStatus = 'Sent';
        """;

    // ---------------- DEVICE SESSIONS ----------------

    public const string CreateDeviceSession = """
        UPDATE dbo.UserDevices WITH (UPDLOCK, HOLDLOCK)
        SET
            DeviceName = @DeviceName,
            Platform = @Platform,
            RefreshTokenHash = @RefreshTokenHash,
            TokenFamilyId = @TokenFamilyId,
            CreatedAtUtc = SYSUTCDATETIME(),
            LastSeenAtUtc = SYSUTCDATETIME(),
            ExpiresAtUtc = @ExpiresAtUtc,
            IdleExpiresAtUtc = @IdleExpiresAtUtc,
            RevokedAtUtc = NULL
        WHERE TenantId = @TenantId
          AND UserId = @UserId
          AND DeviceId = @DeviceId;

        IF @@ROWCOUNT = 0
        BEGIN
            INSERT INTO dbo.UserDevices
            (
                Id,
                TenantId,
                UserId,
                DeviceId,
                DeviceName,
                Platform,
                RefreshTokenHash,
                TokenFamilyId,
                ExpiresAtUtc,
                IdleExpiresAtUtc
            )
            VALUES
            (
                @Id,
                @TenantId,
                @UserId,
                @DeviceId,
                @DeviceName,
                @Platform,
                @RefreshTokenHash,
                @TokenFamilyId,
                @ExpiresAtUtc,
                @IdleExpiresAtUtc
            );
        END;
        """;

    public const string GetDeviceByRefreshTokenHash = """
        SELECT
            Id,
            TenantId,
            UserId,
            DeviceId,
            DeviceName,
            Platform,
            RefreshTokenHash,
            TokenFamilyId,
            CreatedAtUtc,
            LastSeenAtUtc,
            ExpiresAtUtc,
            IdleExpiresAtUtc,
            RevokedAtUtc
        FROM dbo.UserDevices
        WHERE RefreshTokenHash = @RefreshTokenHash;
        """;

    public const string RotateRefreshToken = """
        UPDATE dbo.UserDevices
        SET
            RefreshTokenHash = @NewRefreshTokenHash,
            LastSeenAtUtc = SYSUTCDATETIME(),
            IdleExpiresAtUtc = @NewIdleExpiresAtUtc
        WHERE Id = @Id
          AND RefreshTokenHash = @OldRefreshTokenHash
          AND RevokedAtUtc IS NULL
          AND ExpiresAtUtc > SYSUTCDATETIME()
          AND IdleExpiresAtUtc > SYSUTCDATETIME();
        """;

    public const string RevokeDeviceSession = """
        UPDATE dbo.UserDevices
        SET RevokedAtUtc = SYSUTCDATETIME()
        WHERE TenantId = @TenantId
          AND UserId = @UserId
          AND DeviceId = @DeviceId
          AND RevokedAtUtc IS NULL;
        """;

    public const string GetUserDevices = """
        SELECT
            Id,
            TenantId,
            UserId,
            DeviceId,
            DeviceName,
            Platform,
            CreatedAtUtc,
            LastSeenAtUtc,
            ExpiresAtUtc,
            IdleExpiresAtUtc,
            RevokedAtUtc
        FROM dbo.UserDevices
        WHERE TenantId = @TenantId
          AND UserId = @UserId
        ORDER BY CreatedAtUtc DESC;
        """;


    public const string UpdateDeviceSessionActivity = """
                                                      UPDATE dbo.UserDevices
                                                      SET
                                                          LastSeenAtUtc = SYSUTCDATETIME(),
                                                          IdleExpiresAtUtc = @NewIdleExpiresAtUtc
                                                      WHERE Id = @Id
                                                        AND RefreshTokenHash = @RefreshTokenHash
                                                        AND RevokedAtUtc IS NULL
                                                        AND ExpiresAtUtc > SYSUTCDATETIME()
                                                        AND IdleExpiresAtUtc > SYSUTCDATETIME();
                                                      """;

}
