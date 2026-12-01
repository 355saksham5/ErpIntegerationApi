CREATE TABLE dbo.ProductMargins
(
    Id UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT PK_ProductMargins PRIMARY KEY
        DEFAULT NEWSEQUENTIALID(),

    TenantId UNIQUEIDENTIFIER NOT NULL,

    ProductId NVARCHAR(50) NOT NULL,

    MarginAdmin DECIMAL(5,2) NOT NULL
        CONSTRAINT DF_ProductMargins_MarginAdmin DEFAULT 0,

    MarginSalesman DECIMAL(5,2) NOT NULL
        CONSTRAINT DF_ProductMargins_MarginSalesman DEFAULT 0,

    MarginDiamondRetailer DECIMAL(5,2) NOT NULL
        CONSTRAINT DF_ProductMargins_MarginDiamondRetailer DEFAULT 0,

    MarginGoldRetailer DECIMAL(5,2) NOT NULL
        CONSTRAINT DF_ProductMargins_MarginGoldRetailer DEFAULT 0,

    MarginSilverRetailer DECIMAL(5,2) NOT NULL
        CONSTRAINT DF_ProductMargins_MarginSilverRetailer DEFAULT 0,

    MarginCustomer DECIMAL(5,2) NOT NULL
        CONSTRAINT DF_ProductMargins_MarginCustomer DEFAULT 0,

    
    RowVersion ROWVERSION NOT NULL,

    CONSTRAINT FK_ProductMargins_Products
        FOREIGN KEY (TenantId, ProductId)
        REFERENCES dbo.Products(TenantId, ProductId),

    CONSTRAINT UQ_ProductMargins_Tenant_Product
        UNIQUE (TenantId, ProductId),

    CONSTRAINT CK_ProductMargins_Percentage
        CHECK (
            MarginAdmin BETWEEN 0 AND 100 AND
            MarginSalesman BETWEEN 0 AND 100 AND
            MarginDiamondRetailer BETWEEN 0 AND 100 AND
            MarginGoldRetailer BETWEEN 0 AND 100 AND
            MarginSilverRetailer BETWEEN 0 AND 100 AND
            MarginCustomer BETWEEN 0 AND 100
        )
);