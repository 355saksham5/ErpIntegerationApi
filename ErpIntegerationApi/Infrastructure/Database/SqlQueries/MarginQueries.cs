namespace ErpIntegerationApi.Infrastructure.Database.SqlQueries;

internal static class MarginQueries
{
    public const string GetByProduct = @"
            SELECT
                Id,
                ProductId,
                TenantId,
                MarginAdmin,
                MarginSalesman,
                MarginDiamondRetailer,
                MarginGoldRetailer,
                MarginSilverRetailer,
                MarginCustomer,
                RowVersion
            FROM dbo.ProductMargins
            WHERE TenantId = @TenantId
              AND ProductId = @ProductId;";

    public const string GetById = @"
            SELECT
                Id,
                ProductId,
                TenantId,
                MarginAdmin,
                MarginSalesman,
                MarginDiamondRetailer,
                MarginGoldRetailer,
                MarginSilverRetailer,
                MarginCustomer,
                RowVersion
            FROM dbo.ProductMargins
            WHERE TenantId = @TenantId
              AND Id = @Id;";

    public const string Create = @"
            INSERT INTO dbo.ProductMargins
            (
                ProductId,
                TenantId,
                MarginAdmin,
                MarginSalesman,
                MarginDiamondRetailer,
                MarginGoldRetailer,
                MarginSilverRetailer,
                MarginCustomer
            )
            OUTPUT
                INSERTED.Id,
                INSERTED.RowVersion
            VALUES
            (
                @ProductId,
                @TenantId,
                @MarginAdmin,
                @MarginSalesman,
                @MarginDiamondRetailer,
                @MarginGoldRetailer,
                @MarginSilverRetailer,
                @MarginCustomer
            );";

    public const string Update = @"
            UPDATE dbo.ProductMargins
            SET
                MarginAdmin = @MarginAdmin,
                MarginSalesman = @MarginSalesman,
                MarginDiamondRetailer = @MarginDiamondRetailer,
                MarginGoldRetailer = @MarginGoldRetailer,
                MarginSilverRetailer = @MarginSilverRetailer,
                MarginCustomer = @MarginCustomer
            OUTPUT INSERTED.RowVersion
            WHERE TenantId = @TenantId
              AND ProductId = @ProductId
              AND Id = @Id
              AND RowVersion = @RowVersion;";

    public const string Delete = @"
            DELETE FROM dbo.ProductMargins
            WHERE TenantId = @TenantId
              AND ProductId = @ProductId
              AND Id = @Id
              AND RowVersion = @RowVersion;";
}