namespace ErpIntegerationApi.Infrastructure.Database.SqlQueries;

internal static class ProductQueries
{
    #region Read Queries

    // Returns both active and inactive products for the tenant.
    public const string GetAll = """
                                 SELECT
                                     ProductId,
                                     TenantId,
                                     Name,
                                     DefaultMetric,
                                     PossibleMetrics,
                                     ImagePath,
                                     ReorderQuantity,
                                     CategoryId,
                                     ProductSaleTillDate,
                                     IsActive,
                                     RowVersion
                                 FROM dbo.Products
                                 WHERE TenantId = @TenantId
                                 ORDER BY Name;
                                 """;

    public const string GetById = """
                                  SELECT
                                      ProductId,
                                      TenantId,
                                      Name,
                                      DefaultMetric,
                                      PossibleMetrics,
                                      ImagePath,
                                      ReorderQuantity,
                                      CategoryId,
                                      ProductSaleTillDate,
                                      IsActive,
                                      RowVersion
                                  FROM dbo.Products WITH (UPDLOCK, HOLDLOCK)
                                  WHERE TenantId = @TenantId
                                    AND ProductId = @ProductId;
                                  """;

    #endregion

    #region Write Queries

    public const string Create = """
                                 INSERT INTO dbo.Products
                                 (
                                     ProductId,
                                     TenantId,
                                     Name,
                                     DefaultMetric,
                                     PossibleMetrics,
                                     ImagePath,
                                     ReorderQuantity,
                                     CategoryId,
                                     ProductSaleTillDate,
                                     IsActive
                                 )
                                 VALUES
                                 (
                                     @ProductId,
                                     @TenantId,
                                     @Name,
                                     @DefaultMetric,
                                     @PossibleMetrics,
                                     @ImagePath,
                                     @ReorderQuantity,
                                     @CategoryId,
                                     0,
                                     @IsActive
                                 );
                                 """;

    public const string Update = """
                                 UPDATE dbo.Products
                                 SET
                                     Name = @Name,
                                     DefaultMetric = @DefaultMetric,
                                     PossibleMetrics = @PossibleMetrics,
                                     ImagePath = @ImagePath,
                                     ReorderQuantity = @ReorderQuantity,
                                     CategoryId = @CategoryId,
                                     IsActive = @IsActive
                                 WHERE TenantId = @TenantId
                                   AND ProductId = @ProductId
                                   AND RowVersion = @RowVersion;
                                 """;

    public const string Delete = """
                                 UPDATE dbo.Products
                                 SET IsActive = 0
                                 WHERE TenantId = @TenantId
                                   AND ProductId = @ProductId
                                   AND RowVersion = @RowVersion
                                   AND IsActive = 1;
                                 """;

    #endregion
}
