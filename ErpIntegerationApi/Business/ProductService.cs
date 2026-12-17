using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;
using ErpIntegerationApi.Models.Internal;
using ErpIntegerationApi.Repository;

namespace ErpIntegerationApi.Business;

public sealed class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly ICategoryService _categoryService;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IMarginDataRepository _marginDataRepository;
    private readonly ITransaction _transaction;
    private readonly ILogger<ProductService> _logger;

    public ProductService(
        IProductRepository productRepository,
        ICategoryService categoryService,
        ICategoryRepository categoryRepository,
        IMarginDataRepository marginDataRepository,
        ITransaction transaction,
        ILogger<ProductService> logger)
    {
        _productRepository = productRepository;
        _categoryService = categoryService;
        _categoryRepository = categoryRepository;
        _marginDataRepository = marginDataRepository;
        _transaction = transaction;
        _logger = logger;
    }

    #region Create Product

    public async Task<Product?> CreateAsync(
        Guid tenantId,
        Guid categoryId,
        CreateProductRequestDto request,
        CancellationToken cancellationToken)
    {
        ValidateTenantAndCategory(tenantId, categoryId);
        ValidateProductName(request.Name);

        cancellationToken.ThrowIfCancellationRequested();

        var categories = await _categoryService.GetAllCategoryOfTenantAsync(
            tenantId,
            cancellationToken);

        var category = categories.FirstOrDefault(
            item => item.CategoryId == categoryId);

        if (category is null || (!category.IsActive ?? false))
        {
            throw new InvalidOperationException(
                "The selected category does not exist or is inactive.");
        }

        var defaultMetric = ParseMetric(request.DefaultMetric);
        var possibleMetrics = ParseMetrics(request.PossibleMetrics);

        if (!possibleMetrics.Contains(defaultMetric))
        {
            possibleMetrics.Insert(0, defaultMetric);
        }

        var productId = Guid.NewGuid().ToString("N");

        var product = new Product
        {
            ProductId = productId,
            TenantId = tenantId,
            CategoryId = categoryId,
            Name = request.Name.Trim(),
            DefaultMetric = defaultMetric,
            PossibleMetrics = possibleMetrics,
            ImagePath = request.ImagePath,
            ReorderQuantity = request.ReorderQuantity,
            ProductSaleTillDate = 0,
            IsActive = request.IsActive
        };

        var marginData = new MarginData
        {
            ProductId = productId,
            TenantId = tenantId,
            MarginAdmin = 0,
            MarginSalesman = 0,
            MarginDiamondRetailer = 0,
            MarginGoldRetailer = 0,
            MarginSilverRetailer = 0,
            MarginCustomer = 0
        };

        try
        {
            await _transaction.BeginTransactionAsync();

            var dbTransaction = _transaction.CurrentTransaction
                ?? throw new InvalidOperationException(
                    "Could not start the product creation transaction.");

            cancellationToken.ThrowIfCancellationRequested();

            var productCreated = await _productRepository.CreateAsync(
                product,
                dbTransaction);

            if (productCreated <= 0)
            {
                throw new InvalidOperationException(
                    "Product creation failed.");
            }

            cancellationToken.ThrowIfCancellationRequested();

            await _marginDataRepository.CreateAsync(
                marginData,
                dbTransaction);

            cancellationToken.ThrowIfCancellationRequested();

            var categoryUpdated =
                await _categoryRepository.IncrementProductCountAsync(
                    tenantId,
                    categoryId,
                    dbTransaction);

            if (!categoryUpdated)
            {
                throw new InvalidOperationException(
                    "Could not update the category product count.");
            }

            cancellationToken.ThrowIfCancellationRequested();

            await _transaction.CommitTransactionAsync();

            _logger.LogInformation(
                "Product {ProductId} created successfully for tenant {TenantId} in category {CategoryId}.",
                productId,
                tenantId,
                categoryId);

            return product;
        }
        catch (Exception ex)
        {
            if (_transaction.CurrentTransaction is not null)
            {
                try
                {
                    await _transaction.RollbackTransactionAsync();
                }
                catch (Exception rollbackException)
                {
                    _logger.LogError(
                        rollbackException,
                        "Rollback failed while creating product {ProductId}.",
                        productId);
                }
            }

            _logger.LogError(
                ex,
                "Product creation failed for tenant {TenantId}, category {CategoryId}.",
                tenantId,
                categoryId);

            throw;
        }
    }

    #endregion

    #region Update Product

    public async Task<bool> UpdateAsync(
        Guid tenantId,
        string productId,
        UpdateProductRequestDto request,
        CancellationToken cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("Tenant ID is required.");
        }

        if (string.IsNullOrWhiteSpace(productId))
        {
            throw new ArgumentException("Product ID is required.");
        }

        ValidateProductName(request.Name);

        if (request.RowVersion is null || request.RowVersion.Length == 0)
        {
            throw new ArgumentException(
                "Product row version is required.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var existingProduct = await _productRepository.GetByIdAsync(
            tenantId,
            productId);

        if (existingProduct is null)
        {
            _logger.LogWarning(
                "Product {ProductId} was not found for tenant {TenantId}.",
                productId,
                tenantId);

            return false;
        }

        var defaultMetric = ParseMetric(request.DefaultMetric);
        var possibleMetrics = ParseMetrics(request.PossibleMetrics);

        if (!possibleMetrics.Contains(defaultMetric))
        {
            possibleMetrics.Insert(0, defaultMetric);
        }

        // Preserve system-managed fields.
        // ProductId, TenantId, CategoryId and ProductSaleTillDate
        // are not changed through this update operation.

        existingProduct.Name = request.Name.Trim();
        existingProduct.DefaultMetric = defaultMetric;
        existingProduct.PossibleMetrics = possibleMetrics;
        existingProduct.ImagePath = request.ImagePath;
        existingProduct.ReorderQuantity = request.ReorderQuantity;
        existingProduct.IsActive = request.IsActive;
        existingProduct.RowVersion = request.RowVersion;

        cancellationToken.ThrowIfCancellationRequested();

        var updated = await _productRepository.UpdateAsync(
            existingProduct);

        if (!updated)
        {
            _logger.LogWarning(
                "Product update failed or a row version conflict occurred. ProductId: {ProductId}, TenantId: {TenantId}.",
                productId,
                tenantId);

            return false;
        }

        _logger.LogInformation(
            "Product {ProductId} updated successfully for tenant {TenantId}.",
            productId,
            tenantId);

        return true;
    }

    #endregion

    #region Validation Helpers

    private static void ValidateTenantAndCategory(
        Guid tenantId,
        Guid categoryId)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("Tenant ID is required.");
        }

        if (categoryId == Guid.Empty)
        {
            throw new ArgumentException("Category ID is required.");
        }
    }

    private static void ValidateProductName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Product name is required.");
        }

        if (name.Trim().Length < 2 || name.Trim().Length > 200)
        {
            throw new ArgumentException(
                "Product name must contain between 2 and 200 characters.");
        }
    }

    private static MetricEnum ParseMetric(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            !Enum.TryParse(
                value.Trim(),
                true,
                out MetricEnum metric) ||
            !Enum.IsDefined(metric))
        {
            throw new ArgumentException(
                $"Invalid product metric: '{value}'.");
        }

        return metric;
    }

    private static List<MetricEnum> ParseMetrics(
        IEnumerable<string>? values)
    {
        if (values is null)
        {
            return [];
        }

        return values
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(ParseMetric)
            .Distinct()
            .ToList();
    }

    #endregion
}