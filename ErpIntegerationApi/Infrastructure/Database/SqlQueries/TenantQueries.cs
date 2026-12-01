namespace ErpIntegerationApi.Infrastructure.Database.SqlQueries;

internal static class TenantQueries
{
    public const string GetAll = @"
            SELECT
                TenantId,
                Name,
                Address,
                IsActive
            FROM dbo.Tenants
            ORDER BY Name;";

    public const string GetById = @"
            SELECT
                TenantId,
                Name,
                Address,
                IsActive
            FROM dbo.Tenants
            WHERE TenantId = @TenantId;";

    public const string Create = @"
            INSERT INTO dbo.Tenants
            (
                Name,
                Address,
                IsActive
            )
            OUTPUT INSERTED.TenantId
            VALUES
            (
                @Name,
                @Address,
                @IsActive
            );";

    public const string Update = @"
            UPDATE dbo.Tenants
            SET
                Name = @Name,
                Address = @Address,
                IsActive = @IsActive
            WHERE TenantId = @TenantId;";

    public const string Delete = @"
            UPDATE dbo.Tenants
            SET IsActive = 0
            WHERE TenantId = @TenantId
              AND IsActive = 1;";
}