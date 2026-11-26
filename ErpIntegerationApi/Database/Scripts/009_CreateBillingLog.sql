CREATE TABLE dbo.BillingLogs
(
    BillingLogId UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT PK_BillingLogs PRIMARY KEY
        DEFAULT NEWSEQUENTIALID(),

    TenantId UNIQUEIDENTIFIER NOT NULL,

    BillId NVARCHAR(50) NOT NULL,

    TenantUserId UNIQUEIDENTIFIER NOT NULL,

    BillData NVARCHAR(MAX) NOT NULL,

    CreatedAt DATETIME2 NOT NULL
        CONSTRAINT DF_BillingLogs_CreatedAt
        DEFAULT SYSUTCDATETIME(),

    -- Tenant relationship
    CONSTRAINT FK_BillingLogs_Tenants
        FOREIGN KEY (TenantId)
        REFERENCES dbo.Tenants(TenantId),

    -- Ensures the user belongs to the same tenant
    CONSTRAINT FK_BillingLogs_TenantUsers
        FOREIGN KEY (TenantId, TenantUserId)
        REFERENCES dbo.TenantUsers(TenantId, Id),

    -- Validate bill JSON
    CONSTRAINT CK_BillingLogs_BillData_JSON
        CHECK (ISJSON(BillData) = 1)
);

-- Tenant-wise bill history, newest first
CREATE INDEX IX_BillingLogs_Tenant_CreatedAt
ON dbo.BillingLogs (TenantId, CreatedAt DESC);

-- Search bills by BillId within a tenant
CREATE INDEX IX_BillingLogs_Tenant_BillId
ON dbo.BillingLogs (TenantId, BillId);

-- Search bills by tenant user
CREATE INDEX IX_BillingLogs_Tenant_TenantUser_CreatedAt
ON dbo.BillingLogs (TenantId, TenantUserId, CreatedAt DESC);