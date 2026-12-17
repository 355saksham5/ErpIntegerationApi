CREATE TABLE dbo.TenantUsers
(
    Id UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT PK_TenantUsers PRIMARY KEY
        DEFAULT NEWSEQUENTIALID(),

    TenantId UNIQUEIDENTIFIER NOT NULL,

    UserId NVARCHAR(15) NOT NULL,

    UserType TINYINT NOT NULL
        CONSTRAINT DF_TenantUsers_UserType DEFAULT 4,

    TotalCreditAmount DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_TenantUsers_TotalCreditAmount DEFAULT 0,

    ShouldBePromoted BIT NOT NULL
        CONSTRAINT DF_TenantUsers_ShouldBePromoted DEFAULT 0,

    
    RowVersion ROWVERSION NOT NULL,

    CONSTRAINT FK_TenantUsers_Tenants
        FOREIGN KEY (TenantId)
        REFERENCES dbo.Tenants(TenantId),

    CONSTRAINT FK_TenantUsers_Users
        FOREIGN KEY (UserId)
        REFERENCES dbo.Users(MobNo),

    CONSTRAINT UQ_TenantUsers_Tenant_User
        UNIQUE (TenantId, UserId),

    CONSTRAINT UQ_TenantUsers_Tenant_Id
        UNIQUE (TenantId, Id),

    CONSTRAINT CK_TenantUsers_UserType
        CHECK (UserType BETWEEN 0 AND 5),

    CONSTRAINT CK_TenantUsers_TotalCreditAmount
        CHECK (TotalCreditAmount >= 0)
);

CREATE INDEX IX_TenantUsers_UserId
ON dbo.TenantUsers(UserId);

CREATE NONCLUSTERED INDEX IX_TenantUsers_TenantId_UserId_Id
ON dbo.TenantUsers (TenantId, UserId, Id)
INCLUDE (
    UserType,
    TotalCreditAmount,
    ShouldBePromoted,
    RowVersion
);