CREATE TABLE dbo.BillImportDrafts
(
    ImportDraftId UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT PK_BillImportDrafts PRIMARY KEY
        DEFAULT NEWSEQUENTIALID(),

    TenantId UNIQUEIDENTIFIER NOT NULL,

    TenantUserId UNIQUEIDENTIFIER NOT NULL,

    OriginalFileName NVARCHAR(255) NOT NULL,

    ContentType NVARCHAR(100) NOT NULL,

    ExtractionJson NVARCHAR(MAX) NOT NULL,

    MatchingJson NVARCHAR(MAX) NOT NULL,

    PreviewJson NVARCHAR(MAX) NOT NULL,

    Status TINYINT NOT NULL
        CONSTRAINT DF_BillImportDrafts_Status DEFAULT 0,

    CreatedAt DATETIME2 NOT NULL
        CONSTRAINT DF_BillImportDrafts_CreatedAt
        DEFAULT SYSUTCDATETIME(),

    ExpiresAt DATETIME2 NOT NULL,

    ConfirmedAt DATETIME2 NULL,

    RowVersion ROWVERSION NOT NULL,

    CONSTRAINT FK_BillImportDrafts_Tenants
        FOREIGN KEY (TenantId)
            REFERENCES dbo.Tenants(TenantId),

    CONSTRAINT FK_BillImportDrafts_TenantUsers
        FOREIGN KEY (TenantId, TenantUserId)
            REFERENCES dbo.TenantUsers(TenantId, Id),

    CONSTRAINT CK_BillImportDrafts_Status
        CHECK (Status BETWEEN 0 AND 3),

    CONSTRAINT CK_BillImportDrafts_ExtractionJson
        CHECK (ISJSON(ExtractionJson) = 1),

    CONSTRAINT CK_BillImportDrafts_MatchingJson
        CHECK (ISJSON(MatchingJson) = 1),

    CONSTRAINT CK_BillImportDrafts_PreviewJson
        CHECK (ISJSON(PreviewJson) = 1),

    CONSTRAINT CK_BillImportDrafts_Expiry
        CHECK (ExpiresAt > CreatedAt)
);

CREATE INDEX IX_BillImportDrafts_Tenant_Status_CreatedAt
    ON dbo.BillImportDrafts (TenantId, Status, CreatedAt DESC);

CREATE INDEX IX_BillImportDrafts_Tenant_Expiry
    ON dbo.BillImportDrafts (TenantId, ExpiresAt);
