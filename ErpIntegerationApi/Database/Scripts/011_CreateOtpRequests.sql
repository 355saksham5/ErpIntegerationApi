CREATE TABLE dbo.OtpRequests
(
    Id UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT PK_OtpRequests PRIMARY KEY
        DEFAULT NEWSEQUENTIALID(),

    TenantId UNIQUEIDENTIFIER NOT NULL,

    MobNo NVARCHAR(15) NOT NULL,

    CodeHash BINARY(32) NOT NULL,

    CodeSalt UNIQUEIDENTIFIER NOT NULL,

    Channel NVARCHAR(20) NOT NULL
        CONSTRAINT DF_OtpRequests_Channel DEFAULT 'WhatsApp',

    CreatedAtUtc DATETIME2(0) NOT NULL
        CONSTRAINT DF_OtpRequests_CreatedAtUtc
        DEFAULT SYSUTCDATETIME(),

    ExpiresAtUtc DATETIME2(0) NOT NULL,

    Attempts INT NOT NULL
        CONSTRAINT DF_OtpRequests_Attempts DEFAULT 0,

    MaxAttempts INT NOT NULL,

    ConsumedAtUtc DATETIME2(0) NULL,

    DeliveryStatus NVARCHAR(20) NOT NULL
        CONSTRAINT DF_OtpRequests_DeliveryStatus
        DEFAULT 'Pending',

    CONSTRAINT FK_OtpRequests_Tenants
        FOREIGN KEY (TenantId)
            REFERENCES dbo.Tenants(TenantId),

    CONSTRAINT CK_OtpRequests_Attempts
        CHECK (Attempts >= 0 AND MaxAttempts > 0),

    CONSTRAINT CK_OtpRequests_Channel
        CHECK (Channel IN ('WhatsApp', 'SMS', 'Development')),

    CONSTRAINT CK_OtpRequests_DeliveryStatus
        CHECK (DeliveryStatus IN ('Pending', 'Sent', 'Failed'))
);

-- Tenant-wise OTP lookup and rate limiting
CREATE NONCLUSTERED INDEX IX_OtpRequests_Tenant_MobNo_CreatedAtUtc
ON dbo.OtpRequests
(
    TenantId,
    MobNo,
    CreatedAtUtc DESC
)
INCLUDE
(
    ExpiresAtUtc,
    Attempts,
    MaxAttempts,
    ConsumedAtUtc,
    DeliveryStatus
);

-- Expired OTP cleanup
CREATE NONCLUSTERED INDEX IX_OtpRequests_ExpiresAtUtc
ON dbo.OtpRequests (ExpiresAtUtc);
