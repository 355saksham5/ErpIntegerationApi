namespace ErpIntegerationApi.Infrastructure.Database.SqlQueries;

internal static class ProductUnitConversionQueries
{
    public const string GetByProduct = @"
            SELECT
                Id,
                TenantId,
                ProductId,
                FromMetric,
                ToMetric,
                ConversionRate
            FROM dbo.ProductUnitConversions
            WHERE TenantId = @TenantId
              AND ProductId = @ProductId
            ORDER BY FromMetric, ToMetric;";

    public const string GetById = @"
            SELECT
                Id,
                TenantId,
                ProductId,
                FromMetric,
                ToMetric,
                ConversionRate
            FROM dbo.ProductUnitConversions
            WHERE TenantId = @TenantId
              AND Id = @Id;";

    public const string Create = @"
            INSERT INTO dbo.ProductUnitConversions
            (
                TenantId,
                ProductId,
                FromMetric,
                ToMetric,
                ConversionRate
            )
            OUTPUT INSERTED.Id
            VALUES
            (
                @TenantId,
                @ProductId,
                @FromMetric,
                @ToMetric,
                @ConversionRate
            );";

    public const string Update = @"
            UPDATE dbo.ProductUnitConversions
            SET
                FromMetric = @FromMetric,
                ToMetric = @ToMetric,
                ConversionRate = @ConversionRate
            WHERE TenantId = @TenantId
              AND Id = @Id
              AND ProductId = @ProductId;";

    public const string Delete = @"
            DELETE FROM dbo.ProductUnitConversions
            WHERE TenantId = @TenantId
              AND Id = @Id
              AND ProductId = @ProductId;";
}