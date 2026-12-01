namespace ErpIntegerationApi.Infrastructure.Database.SqlQueries;

internal static class BatchQueries
{
    public const string GetAll = @"
            SELECT
                BatchId,
                ProductId,
                TenantId,
                ExpiryDate,
                PurchaseDate,
                Weight,
                Mrp,
                CostPrice,
                RowVersion
            FROM dbo.Batches
            WHERE TenantId = @TenantId
            ORDER BY PurchaseDate DESC;";

    public const string GetByProduct = @"
            SELECT
                BatchId,
                ProductId,
                TenantId,
                ExpiryDate,
                PurchaseDate,
                Weight,
                Mrp,
                CostPrice,
                RowVersion
            FROM dbo.Batches
            WHERE TenantId = @TenantId
              AND ProductId = @ProductId
            ORDER BY PurchaseDate DESC;";

    public const string GetById = @"
            SELECT
                BatchId,
                ProductId,
                TenantId,
                ExpiryDate,
                PurchaseDate,
                Weight,
                Mrp,
                CostPrice,
                RowVersion
            FROM dbo.Batches
            WHERE TenantId = @TenantId
              AND BatchId = @BatchId;";

    public const string Create = @"
            INSERT INTO dbo.Batches
            (
                TenantId,
                ProductId,
                ExpiryDate,
                PurchaseDate,
                Weight,
                Mrp,
                CostPrice
            )
            OUTPUT
                INSERTED.BatchId,
                INSERTED.RowVersion
            VALUES
            (
                @TenantId,
                @ProductId,
                @ExpiryDate,
                @PurchaseDate,
                @Weight,
                @Mrp,
                @CostPrice
            );";

    public const string Update = @"
            UPDATE dbo.Batches
            SET
                ExpiryDate = @ExpiryDate,
                PurchaseDate = @PurchaseDate,
                Weight = @Weight,
                Mrp = @Mrp,
                CostPrice = @CostPrice
            OUTPUT INSERTED.RowVersion
            WHERE TenantId = @TenantId
              AND BatchId = @BatchId
              AND ProductId = @ProductId
              AND RowVersion = @RowVersion;";
}