CREATE TABLE dbo.UserDevices
(
    Id UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT PK_UserDevices PRIMARY KEY
        DEFAULT NEWSEQUENTIALID(),

    TenantId UNIQUEIDENTIFIER NOT NULL,

    UserId NVARCHAR(15) NOT NULL,

    DeviceId NVARCHAR(100) NOT NULL,

    DeviceName NVARCHAR(150) NULL,

    Platform NVARCHAR(30) NULL,

    RefreshTokenHash BINARY(32) NOT NULL,

    TokenFamilyId UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT DF_UserDevices_TokenFamilyId
        DEFAULT NEWID(),

    CreatedAtUtc DATETIME2(0) NOT NULL
        CONSTRAINT DF_UserDevices_CreatedAtUtc
        DEFAULT SYSUTCDATETIME(),

    LastSeenAtUtc DATETIME2(0) NOT NULL
        CONSTRAINT DF_UserDevices_LastSeenAtUtc
        DEFAULT SYSUTCDATETIME(),

    ExpiresAtUtc DATETIME2(0) NOT NULL,

    IdleExpiresAtUtc DATETIME2(0) NOT NULL,

    RevokedAtUtc DATETIME2(0) NULL,

    RowVersion ROWVERSION NOT NULL,

    CONSTRAINT FK_UserDevices_Tenants
        FOREIGN KEY (TenantId)
            REFERENCES dbo.Tenants(TenantId),

    CONSTRAINT FK_UserDevices_Users
        FOREIGN KEY (UserId)
            REFERENCES dbo.Users(MobNo),

    CONSTRAINT UQ_UserDevices_Tenant_User_Device
        UNIQUE (TenantId, UserId, DeviceId)
);

CREATE NONCLUSTERED INDEX IX_UserDevices_Tenant_UserId
ON dbo.UserDevices (TenantId, UserId)
INCLUDE
(
    DeviceId,
    DeviceName,
    Platform,
    CreatedAtUtc,
    LastSeenAtUtc,
    ExpiresAtUtc,
    IdleExpiresAtUtc,
    RevokedAtUtc
);

CREATE NONCLUSTERED INDEX IX_UserDevices_RefreshTokenHash
ON dbo.UserDevices (RefreshTokenHash);

CREATE NONCLUSTERED INDEX IX_UserDevices_TokenFamilyId
ON dbo.UserDevices (TokenFamilyId);
