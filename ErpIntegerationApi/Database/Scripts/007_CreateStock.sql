CREATE TABLE dbo.Stocks
(
    StockId UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT PK_Stocks PRIMARY KEY
        DEFAULT NEWSEQUENTIALID(),

    TenantId UNIQUEIDENTIFIER NOT NULL,

    ProductId NVARCHAR(50) NOT NULL,

    BatchId UNIQUEIDENTIFIER NOT NULL,

    AvailableQuantity DECIMAL(18,3) NOT NULL
        CONSTRAINT DF_Stocks_AvailableQuantity DEFAULT 0,

    RowVersion ROWVERSION NOT NULL,

    -- Tenant-aware product relationship
    CONSTRAINT FK_Stocks_Products
        FOREIGN KEY (TenantId, ProductId)
        REFERENCES dbo.Products(TenantId, ProductId),

    -- Tenant-aware batch relationship
    CONSTRAINT FK_Stocks_Batches
        FOREIGN KEY (TenantId, BatchId)
        REFERENCES dbo.Batches(TenantId, BatchId),

    -- One stock record per tenant, product and batch
    CONSTRAINT UQ_Stocks_Tenant_Product_Batch
        UNIQUE (TenantId, ProductId, BatchId),

    CONSTRAINT CK_Stocks_AvailableQuantity
        CHECK (AvailableQuantity >= 0)
);

-- Product-wise stock lookup within a tenant
CREATE INDEX IX_Stocks_Tenant_Product
ON dbo.Stocks(TenantId, ProductId);

-- Batch-wise stock lookup within a tenant
CREATE INDEX IX_Stocks_Tenant_Batch
ON dbo.Stocks(TenantId, BatchId);