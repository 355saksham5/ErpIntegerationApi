namespace ErpIntegerationApi.Infrastructure.Database.SqlQueries;

internal static class StockQueries
{
    public const string GetByProduct = @"
            SELECT
                StockId,
                TenantId,
                ProductId,
                BatchId,
                AvailableQuantity,
                RowVersion
            FROM dbo.Stocks
            WHERE TenantId = @TenantId
              AND ProductId = @ProductId
            ORDER BY BatchId;";


    public const string GetByBatch = @"
            SELECT
                StockId,
                TenantId,
                ProductId,
                BatchId,
                AvailableQuantity,
                RowVersion
            FROM dbo.Stocks
            WHERE TenantId = @TenantId
              AND ProductId = @ProductId
              AND BatchId = @BatchId;";


    public const string Create = @"
            INSERT INTO dbo.Stocks
            (
                TenantId,
                ProductId,
                BatchId,
                AvailableQuantity
            )
            OUTPUT INSERTED.StockId
            VALUES
            (
                @TenantId,
                @ProductId,
                @BatchId,
                @AvailableQuantity
            );";


    // Must run inside an explicit transaction.
    // UPDLOCK prevents competing transactions from acquiring
    // conflicting update locks.
    // HOLDLOCK retains locks until transaction completion and
    // protects the missing-key range as well.
    public const string GetForUpdate = @"
            SELECT
                StockId,
                TenantId,
                ProductId,
                BatchId,
                AvailableQuantity,
                RowVersion
            FROM dbo.Stocks WITH (UPDLOCK, HOLDLOCK)
            WHERE TenantId = @TenantId
              AND ProductId = @ProductId
              AND BatchId = @BatchId;";


    public const string UpdateQuantity = @"
            UPDATE dbo.Stocks
            SET AvailableQuantity = @AvailableQuantity
            WHERE TenantId = @TenantId
              AND ProductId = @ProductId
              AND BatchId = @BatchId
              AND StockId = @StockId
              AND RowVersion = @RowVersion;";


    public const string DeductQuantity = @"
            UPDATE dbo.Stocks
            SET AvailableQuantity = AvailableQuantity - @Quantity
            WHERE TenantId = @TenantId
              AND ProductId = @ProductId
              AND BatchId = @BatchId
              AND AvailableQuantity >= @Quantity
              AND @Quantity > 0
              AND RowVersion = @RowVersion;";


    public const string AddQuantity = @"
            UPDATE dbo.Stocks
            SET AvailableQuantity = AvailableQuantity + @Quantity
            WHERE TenantId = @TenantId
              AND ProductId = @ProductId
              AND BatchId = @BatchId
              AND @Quantity > 0
              AND RowVersion = @RowVersion;";


    public const string DeleteIfZero = @"
            DELETE FROM dbo.Stocks
            WHERE TenantId = @TenantId
              AND ProductId = @ProductId
              AND BatchId = @BatchId
              AND AvailableQuantity = 0;";
}