namespace ErpIntegerationApi.Infrastructure.Database.SqlQueries;

internal static class TenantUserQueries
{
    public const string GetAll = @"
    SELECT COUNT_BIG(1)
    FROM dbo.TenantUsers
    WHERE TenantId = @TenantId;

    SELECT
        Id,
        TenantId,
        UserId,
        UserType,
        TotalCreditAmount,
        ShouldBePromoted,
        RowVersion
    FROM dbo.TenantUsers
    WHERE TenantId = @TenantId
    ORDER BY UserId, Id
    OFFSET @Offset ROWS
    FETCH NEXT @PageSize ROWS ONLY;";

    public const string GetById = @"
            SELECT
                Id,
                TenantId,
                UserId,
                UserType,
                TotalCreditAmount,
                ShouldBePromoted,
                RowVersion
            FROM dbo.TenantUsers
            WHERE TenantId = @TenantId
              AND Id = @Id;";

    public const string GetByUser = @"
            SELECT
                Id,
                TenantId,
                UserId,
                UserType,
                TotalCreditAmount,
                ShouldBePromoted,
                RowVersion
            FROM dbo.TenantUsers
            WHERE TenantId = @TenantId
              AND UserId = @UserId;";

    public const string Create = @"
            INSERT INTO dbo.TenantUsers
            (
                TenantId,
                UserId,
                UserType,
                TotalCreditAmount,
                ShouldBePromoted
            )
            OUTPUT
                INSERTED.Id,
                INSERTED.RowVersion
            VALUES
            (
                @TenantId,
                @UserId,
                @UserType,
                @TotalCreditAmount,
                @ShouldBePromoted
            );";

    public const string Update = @"
            UPDATE dbo.TenantUsers
            SET
                UserType = @UserType,
                TotalCreditAmount = @TotalCreditAmount,
                ShouldBePromoted = @ShouldBePromoted
            OUTPUT INSERTED.RowVersion
            WHERE TenantId = @TenantId
              AND Id = @Id
              AND RowVersion = @RowVersion;";

    public const string Delete = @"
            DELETE FROM dbo.TenantUsers
            WHERE TenantId = @TenantId
              AND UserId = @UserId
              AND RowVersion = @RowVersion
              AND NOT EXISTS
              (
                  SELECT 1
                  FROM dbo.BillingLogs
                  WHERE TenantId = @TenantId
                    AND TenantUserId = @Id
              );";
}