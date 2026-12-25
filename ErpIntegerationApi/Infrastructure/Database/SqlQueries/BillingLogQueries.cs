
namespace ErpIntegerationApi.Infrastructure.Database.SqlQueries;

internal static class BillingLogQueries
{
    public const string GetAll = @"
        SELECT
            BillingLogId,
            TenantId,
            BillId,
            TenantUserId,
            BillData,
            RequestId,
            CreatedAt
        FROM dbo.BillingLogs
        WHERE TenantId = @TenantId
        ORDER BY CreatedAt DESC;";

    public const string GetByBillId = @"
        SELECT
            BillingLogId,
            TenantId,
            BillId,
            TenantUserId,
            BillData,
            RequestId,
            CreatedAt
        FROM dbo.BillingLogs
        WHERE TenantId = @TenantId
          AND BillId = @BillId
        ORDER BY CreatedAt DESC;";

    public const string GetById = @"
        SELECT
            BillingLogId,
            TenantId,
            BillId,
            TenantUserId,
            BillData,
            RequestId,
            CreatedAt
        FROM dbo.BillingLogs
        WHERE TenantId = @TenantId
          AND BillingLogId = @BillingLogId;";

    public const string GetByTenantUser = @"
        SELECT
            BillingLogId,
            TenantId,
            BillId,
            TenantUserId,
            BillData,
            RequestId,
            CreatedAt
        FROM dbo.BillingLogs
        WHERE TenantId = @TenantId
          AND TenantUserId = @TenantUserId
        ORDER BY CreatedAt DESC;";

    public const string GetByRequestId = @"
        SELECT
            BillingLogId,
            TenantId,
            BillId,
            TenantUserId,
            BillData,
            RequestId,
            CreatedAt
        FROM dbo.BillingLogs
        WHERE TenantId = @TenantId
          AND RequestId = @RequestId;";

    public const string Create = @"
        INSERT INTO dbo.BillingLogs
        (
            TenantId,
            BillId,
            TenantUserId,
            BillData,
            RequestId
        )
        OUTPUT
            INSERTED.BillingLogId,
            INSERTED.CreatedAt
        VALUES
        (
            @TenantId,
            @BillId,
            @TenantUserId,
            @BillData,
            @RequestId
        );";
}
