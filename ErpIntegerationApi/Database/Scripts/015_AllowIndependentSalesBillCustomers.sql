SET XACT_ABORT ON;

BEGIN TRANSACTION;

-- Make registered-user association optional.
-- Customer details are stored in BillingLogs.BillData.

IF EXISTS
(
    SELECT 1
    FROM sys.columns
    WHERE object_id = OBJECT_ID('dbo.BillingLogs')
      AND name = 'TenantUserId'
      AND is_nullable = 0
)
BEGIN
ALTER TABLE dbo.BillingLogs
ALTER COLUMN TenantUserId UNIQUEIDENTIFIER NULL;
END;

-- Keep the original tenant-user foreign key.
-- SQL Server permits NULL in the nullable FK column.

COMMIT TRANSACTION;
