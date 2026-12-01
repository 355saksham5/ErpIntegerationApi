CREATE TABLE dbo.ProductUnitConversions
(
    Id UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT PK_ProductUnitConversions PRIMARY KEY
        DEFAULT NEWSEQUENTIALID(),

    TenantId UNIQUEIDENTIFIER NOT NULL,

    ProductId NVARCHAR(50) NOT NULL,

    FromMetric TINYINT NOT NULL,

    ToMetric TINYINT NOT NULL,

    ConversionRate DECIMAL(18,6) NOT NULL,

    -- Foreign key to Products
    CONSTRAINT FK_ProductUnitConversions_Products
        FOREIGN KEY (TenantId, ProductId)
        REFERENCES dbo.Products(TenantId, ProductId),

    -- Prevent duplicate conversion definitions
    CONSTRAINT UQ_ProductUnitConversions
        UNIQUE (TenantId, ProductId, FromMetric, ToMetric),

    -- Conversion rate must be positive
    CONSTRAINT CK_ProductUnitConversions_Rate
        CHECK (ConversionRate > 0),

    -- Source and target units must differ
    CONSTRAINT CK_ProductUnitConversions_DifferentMetrics
        CHECK (FromMetric <> ToMetric),

    -- Valid MetricEnum values (0–9)
    CONSTRAINT CK_ProductUnitConversions_Metrics
        CHECK (FromMetric BETWEEN 0 AND 9 AND ToMetric BETWEEN 0 AND 9)
);

-- Additional index for product-wise conversion lookup
CREATE INDEX IX_ProductUnitConversions_Tenant_Product
ON dbo.ProductUnitConversions (TenantId, ProductId);