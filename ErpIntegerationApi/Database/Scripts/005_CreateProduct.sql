CREATE TABLE dbo.Products
(
    ProductId NVARCHAR(50) NOT NULL,

    TenantId UNIQUEIDENTIFIER NOT NULL,

    Name NVARCHAR(200) NOT NULL,

    DefaultMetric TINYINT NOT NULL
        CONSTRAINT DF_Products_DefaultMetric DEFAULT 0,

    PossibleMetrics NVARCHAR(MAX) NOT NULL
        CONSTRAINT DF_Products_PossibleMetrics DEFAULT N'[]',

    ImagePath NVARCHAR(500) NULL,

    ReorderQuantity DECIMAL(18,3) NOT NULL
        CONSTRAINT DF_Products_ReorderQuantity DEFAULT 0,

    CategoryId UNIQUEIDENTIFIER NOT NULL,

    ProductSaleTillDate DECIMAL(18,3) NOT NULL
        CONSTRAINT DF_Products_ProductSaleTillDate DEFAULT 0,

    IsActive BIT NOT NULL
        CONSTRAINT DF_Products_IsActive DEFAULT 1,

    RowVersion ROWVERSION NOT NULL,

    CONSTRAINT PK_Products
        PRIMARY KEY (TenantId, ProductId),

    CONSTRAINT FK_Products_Tenants
        FOREIGN KEY (TenantId)
        REFERENCES dbo.Tenants(TenantId),

    CONSTRAINT FK_Products_Categories
        FOREIGN KEY (TenantId, CategoryId)
        REFERENCES dbo.Categories(TenantId, CategoryId),

    CONSTRAINT CK_Products_Name_NotEmpty
        CHECK (LEN(LTRIM(RTRIM(Name))) > 0),

    CONSTRAINT CK_Products_DefaultMetric
        CHECK (DefaultMetric BETWEEN 0 AND 9),

    CONSTRAINT CK_Products_PossibleMetrics_JSON
        CHECK (
            ISJSON(PossibleMetrics) = 1
            AND LEFT(LTRIM(PossibleMetrics), 1) = '['
        ),

    CONSTRAINT CK_Products_ReorderQuantity
        CHECK (ReorderQuantity >= 0),

    CONSTRAINT CK_Products_ProductSaleTillDate
        CHECK (ProductSaleTillDate >= 0)
);
GO

-- Prevent duplicate product names within the same tenant
CREATE UNIQUE INDEX UX_Products_Tenant_Name
ON dbo.Products (TenantId, Name);
GO

-- Tenant-wise category lookup
CREATE INDEX IX_Products_Tenant_Category
ON dbo.Products (TenantId, CategoryId);
GO
