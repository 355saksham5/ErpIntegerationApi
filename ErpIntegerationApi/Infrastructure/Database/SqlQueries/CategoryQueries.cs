namespace ErpIntegerationApi.Infrastructure.Database.SqlQueries;

internal static class CategoryQueries
{
    // ==========================================
    // GET ALL ACTIVE CATEGORIES
    // ==========================================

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


    // ==========================================
    // GET CATEGORY BY NAME
    // ==========================================

    public const string GetByName = @"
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
          AND Name = @CategoryName
          AND IsActive = 1;";


    // ==========================================
    // CREATE CATEGORY
    // ==========================================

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
            0,
            1
        );";


    // ==========================================
    // UPDATE CATEGORY
    // ==========================================

    public const string Update = @"
        UPDATE dbo.Categories
        SET
            Name = @Name,
            ImagePath = @ImagePath,
            IsActive = @IsActive
        WHERE TenantId = @TenantId
          AND CategoryId = @CategoryId
          AND RowVersion = @RowVersion
          AND IsActive = 1;";


    // ==========================================
    // DELETE CATEGORY (SOFT DELETE)
    // ==========================================

    public const string Delete = @"
        UPDATE dbo.Categories
        SET
            IsActive = 0
        WHERE TenantId = @TenantId
          AND Name = @CategoryName
          AND RowVersion = @RowVersion
          AND ProductCount = 0
          AND IsActive = 1;";


    // ==========================================
    // INCREMENT PRODUCT COUNT
    // ==========================================

    public const string IncrementProductCount = @"
        UPDATE dbo.Categories
        SET ProductCount = ProductCount + 1
        WHERE TenantId = @TenantId
          AND CategoryId = @CategoryId
          AND IsActive = 1;";


    // ==========================================
    // DECREMENT PRODUCT COUNT
    // ==========================================

    public const string DecrementProductCount = @"
        UPDATE dbo.Categories
        SET ProductCount = ProductCount - 1
        WHERE TenantId = @TenantId
          AND CategoryId = @CategoryId
          AND IsActive = 1
          AND ProductCount > 0;";
}
