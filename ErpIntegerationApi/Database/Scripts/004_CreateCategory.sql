CREATE TABLE dbo.Categories
(
    CategoryId UNIQUEIDENTIFIER NOT NULL
        CONSTRAINT PK_Categories PRIMARY KEY
        DEFAULT NEWSEQUENTIALID(),

    TenantId UNIQUEIDENTIFIER NOT NULL,

    Name NVARCHAR(150) NOT NULL,

    ImagePath NVARCHAR(500) NULL,

    ProductCount INT NOT NULL
        CONSTRAINT DF_Categories_ProductCount DEFAULT 0,

    IsActive BIT NOT NULL
        CONSTRAINT DF_Categories_IsActive DEFAULT 1,

    RowVersion ROWVERSION NOT NULL,

    CONSTRAINT FK_Categories_Tenants
        FOREIGN KEY (TenantId)
        REFERENCES dbo.Tenants(TenantId),

    CONSTRAINT UQ_Categories_Tenant_Category
        UNIQUE (TenantId, CategoryId),

    CONSTRAINT CK_Categories_Name_NotEmpty
        CHECK (LEN(LTRIM(RTRIM(Name))) > 0),

    CONSTRAINT CK_Categories_ProductCount
        CHECK (ProductCount >= 0)
);

CREATE UNIQUE INDEX UX_Categories_Tenant_Name
ON dbo.Categories(TenantId, Name);