
/*
    Sales Billing safeguards

    1. Adds RequestId for idempotent bill creation.
    2. Creates tenant-specific bill sequence storage.
    3. Enforces tenant-wise bill serial uniqueness.

    Existing BillingLogs records are preserved.
*/

SET XACT_ABORT ON;

------------------------------------------------------------
-- STEP 1: Add RequestId column
------------------------------------------------------------

IF COL_LENGTH('dbo.BillingLogs', 'RequestId') IS NULL
BEGIN
    ALTER TABLE dbo.BillingLogs
    ADD RequestId UNIQUEIDENTIFIER NULL;
END;
GO

------------------------------------------------------------
-- STEP 2: Create RequestId unique index
------------------------------------------------------------

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.BillingLogs')
      AND name = 'UX_BillingLogs_Tenant_RequestId'
)
BEGIN
    CREATE UNIQUE INDEX UX_BillingLogs_Tenant_RequestId
    ON dbo.BillingLogs (TenantId, RequestId)
    WHERE RequestId IS NOT NULL;
END;
GO

------------------------------------------------------------
-- STEP 3: Create tenant bill sequence table
------------------------------------------------------------

IF OBJECT_ID('dbo.TenantBillSequences', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.TenantBillSequences
    (
        TenantId UNIQUEIDENTIFIER NOT NULL,

        LastSequence BIGINT NOT NULL
            CONSTRAINT DF_TenantBillSequences_LastSequence
            DEFAULT (0),

        UpdatedAt DATETIME2 NOT NULL
            CONSTRAINT DF_TenantBillSequences_UpdatedAt
            DEFAULT SYSUTCDATETIME(),

        CONSTRAINT PK_TenantBillSequences
            PRIMARY KEY (TenantId),

        CONSTRAINT FK_TenantBillSequences_Tenants
            FOREIGN KEY (TenantId)
            REFERENCES dbo.Tenants(TenantId),

        CONSTRAINT CK_TenantBillSequences_LastSequence
            CHECK (LastSequence >= 0)
    );
END;
GO

------------------------------------------------------------
-- STEP 4: Check historical bill serial duplicates
------------------------------------------------------------

IF EXISTS
(
    SELECT TenantId, BillId
    FROM dbo.BillingLogs
    GROUP BY TenantId, BillId
    HAVING COUNT(*) > 1
)
BEGIN
    THROW 51001,
        'Duplicate tenant bill serial numbers exist in BillingLogs. Resolve them before applying this migration.',
        1;
END;
GO

------------------------------------------------------------
-- STEP 5: Create tenant bill serial unique index
------------------------------------------------------------

IF NOT EXISTS
(
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.BillingLogs')
      AND name = 'UX_BillingLogs_Tenant_BillId'
)
BEGIN
    CREATE UNIQUE INDEX UX_BillingLogs_Tenant_BillId
    ON dbo.BillingLogs (TenantId, BillId);
END;
GO
