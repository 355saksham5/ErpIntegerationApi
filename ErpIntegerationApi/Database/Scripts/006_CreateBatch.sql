CREATE TABLE dbo.Batches
(
    BatchId UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT PK_Batches PRIMARY KEY
        DEFAULT NEWSEQUENTIALID(),

    TenantId UNIQUEIDENTIFIER NOT NULL,

    ProductId NVARCHAR(50) NOT NULL,

    ExpiryDate DATETIME2 NULL,

    PurchaseDate DATETIME2 NOT NULL
        CONSTRAINT DF_Batches_PurchaseDate DEFAULT GETDATE(),

    Weight DECIMAL(18,3) NOT NULL
        CONSTRAINT DF_Batches_Weight DEFAULT 0,

    Mrp DECIMAL(18,2) NOT NULL,

    CostPrice DECIMAL(18,2) NOT NULL
        CONSTRAINT DF_Batches_CostPrice DEFAULT 0,

    RowVersion ROWVERSION NOT NULL,

    -- Tenant relationship
    CONSTRAINT FK_Batches_Products
        FOREIGN KEY (TenantId, ProductId)
        REFERENCES dbo.Products(TenantId, ProductId),

    -- Required for tenant-aware Stock foreign key
    CONSTRAINT UQ_Batches_Tenant_Batch
        UNIQUE (TenantId, BatchId),

    CONSTRAINT CK_Batches_Weight
        CHECK (Weight >= 0),

    CONSTRAINT CK_Batches_Mrp
        CHECK (Mrp >= 0),

    CONSTRAINT CK_Batches_CostPrice
        CHECK (CostPrice >= 0)
);

-- Product-wise batch lookup within a tenant
CREATE INDEX IX_Batches_Tenant_Product
ON dbo.Batches(TenantId, ProductId);

-- Expiry-based batch lookup within a tenant
CREATE INDEX IX_Batches_Tenant_Expiry
ON dbo.Batches(TenantId, ExpiryDate);