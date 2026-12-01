namespace ErpIntegerationApi.Infrastructure.Database.SqlQueries;

internal static class CategoryQueries
{
    public const string GetAll = @"
            SELECT
                CategoryId,
                TenantId,
                Name,
                ImagePath,
                ProductCount,
                IsActive,
                RowVersion
            FROM dbo.Categories
            WHERE TenantId = @TenantId
              AND IsActive = 1
            ORDER BY Name;";

    public const string GetById = @"
            SELECT
                CategoryId,
                TenantId,
                Name,
                ImagePath,
                ProductCount,
                IsActive,
                RowVersion
            FROM dbo.Categories
            WHERE TenantId = @TenantId
              AND CategoryId = @CategoryId;";

    public const string Create = @"
            INSERT INTO dbo.Categories
            (
                TenantId,
                Name,
                ImagePath,
                ProductCount,
                IsActive
            )
            VALUES
            (
                @TenantId,
                @Name,
                @ImagePath,
                @ProductCount,
                1
            );";

    public const string Update = @"
            UPDATE dbo.Categories
            SET
                Name = @Name,
                ImagePath = @ImagePath,
                IsActive = @IsActive
            WHERE TenantId = @TenantId
              AND CategoryId = @CategoryId
              AND RowVersion = @RowVersion;";

    public const string Delete = @"
            UPDATE dbo.Categories
            SET IsActive = 0
            WHERE TenantId = @TenantId
              AND CategoryId = @CategoryId
              AND RowVersion = @RowVersion
              AND ProductCount = 0;";

    public const string IncrementProductCount = @"
            UPDATE dbo.Categories
            SET ProductCount = ProductCount + 1
            WHERE TenantId = @TenantId
              AND CategoryId = @CategoryId
              AND IsActive = 1;";

    public const string DecrementProductCount = @"
            UPDATE dbo.Categories
            SET ProductCount = ProductCount - 1
            WHERE TenantId = @TenantId
              AND CategoryId = @CategoryId
              AND ProductCount > 0;";
}