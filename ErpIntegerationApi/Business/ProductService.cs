using System.Data;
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
    private readonly IBatchRepository _batchRepository;
    private readonly IStocksRepository _stocksRepository;
    private readonly ITransaction _transaction;
    private readonly ILogger<ProductService> _logger;

    public ProductService(
        IProductRepository productRepository,
        ICategoryService categoryService,
        ICategoryRepository categoryRepository,
        IMarginDataRepository marginDataRepository,
        IBatchRepository batchRepository,
        IStocksRepository stocksRepository,
        ITransaction transaction,
        ILogger<ProductService> logger)
    {
        _productRepository = productRepository;
        _categoryService = categoryService;
        _categoryRepository = categoryRepository;
        _marginDataRepository = marginDataRepository;
        _batchRepository = batchRepository;
        _stocksRepository = stocksRepository;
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
        ArgumentNullException.ThrowIfNull(request);

        ValidateTenantAndCategory(tenantId, categoryId);
        ValidateProductName(request.Name);
        cancellationToken.ThrowIfCancellationRequested();

        var categories = await _categoryService.GetAllCategoryOfTenantAsync(
            tenantId,
            cancellationToken);

        var category = categories.FirstOrDefault(
            item => item.CategoryId == categoryId);

        if (category is null || (!category.IsActive ?? false))
            throw new InvalidOperationException(
                "The selected category does not exist or is inactive.");

        var defaultMetric = ParseMetric(request.DefaultMetric);
        var possibleMetrics = ParseMetrics(request.PossibleMetrics);

        if (!possibleMetrics.Contains(defaultMetric))
            possibleMetrics.Insert(0, defaultMetric);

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
            var dbTransaction = GetCurrentTransaction();

            cancellationToken.ThrowIfCancellationRequested();

            var productCreated = await _productRepository.CreateAsync(
                product, dbTransaction);

            if (productCreated <= 0)
                throw new InvalidOperationException("Product creation failed.");

            await _marginDataRepository.CreateAsync(
                marginData, dbTransaction);

            cancellationToken.ThrowIfCancellationRequested();

            var categoryUpdated =
                await _categoryRepository.IncrementProductCountAsync(
                    tenantId, categoryId, dbTransaction);

            if (!categoryUpdated)
                throw new InvalidOperationException(
                    "Could not update the category product count.");

            cancellationToken.ThrowIfCancellationRequested();

            await _transaction.CommitTransactionAsync();

            _logger.LogInformation(
                "Product {ProductId} created for tenant {TenantId}.",
                productId, tenantId);

            return product;
        }
        catch
        {
            await RollbackSafelyAsync("creating product", productId);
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
        ArgumentNullException.ThrowIfNull(request);

        ValidateTenantAndProduct(tenantId, productId);
        ValidateProductName(request.Name);
        ValidateRowVersion(request.RowVersion, "Product");

        cancellationToken.ThrowIfCancellationRequested();

        var existingProduct = await _productRepository.GetByIdAsync(
            tenantId, productId);

        if (existingProduct is null)
            return false;

        ApplyProductChanges(existingProduct, request);

        cancellationToken.ThrowIfCancellationRequested();

        var updated = await _productRepository.UpdateAsync(existingProduct);

        if (!updated)
        {
            _logger.LogWarning(
                "Product update failed or rowversion conflict. ProductId: {ProductId}.",
                productId);
            return false;
        }

        _logger.LogInformation(
            "Product {ProductId} updated for tenant {TenantId}.",
            productId, tenantId);

        return true;
    }

    #endregion

    #region Update Product And Inventory

    public async Task<bool> UpdateInventoryAsync(
        Guid tenantId,
        string productId,
        UpdateProductInventoryRequestDto request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        ValidateTenantAndProduct(tenantId, productId);

        if (request.Product is null)
            throw new ArgumentException("Product details are required.");

        if (request.Margins is null)
            throw new ArgumentException("Product margin details are required.");

        ValidateProductName(request.Product.Name);
        ValidateRowVersion(request.Product.RowVersion, "Product");
        ValidateMargins(request.Margins);

        var requestedBatches = request.Batches ?? [];
        ValidateBatches(requestedBatches);

        var duplicateBatchIds = requestedBatches
            .Where(x => x.BatchId.HasValue && x.BatchId.Value != Guid.Empty)
            .GroupBy(x => x.BatchId)
            .Any(group => group.Count() > 1);

        if (duplicateBatchIds)
            throw new ArgumentException(
                "The same batch cannot be submitted more than once.");

        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            await _transaction.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);

            var dbTransaction = GetCurrentTransaction();

            var existingProduct = await _productRepository.GetByIdAsync(
                tenantId, productId, dbTransaction);

            if (existingProduct is null ||
                !VersionsMatch(
                    existingProduct.RowVersion,
                    request.Product.RowVersion))
            {
                throw new DBConcurrencyException(
                    "Product was modified or could not be found. Refresh and try again.");
            }

            cancellationToken.ThrowIfCancellationRequested();

            ApplyProductChanges(existingProduct, request.Product);

            var productUpdated = await _productRepository.UpdateAsync(
                existingProduct, dbTransaction);

            if (!productUpdated)
                throw new DBConcurrencyException(
                    "Product update failed because the product was modified.");

            await UpdateMarginsAsync(
                tenantId, productId, request.Margins, dbTransaction);

            cancellationToken.ThrowIfCancellationRequested();

            var existingBatches = (
                await _batchRepository.GetByProductAsync(
                    tenantId, productId, dbTransaction))
                .ToDictionary(batch => batch.BatchId);

            foreach (var requestedBatch in requestedBatches)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!requestedBatch.BatchId.HasValue ||
                    requestedBatch.BatchId.Value == Guid.Empty)
                {
                    await CreateBatchAndStockAsync(
                        tenantId, productId, requestedBatch, dbTransaction);
                    continue;
                }

                var batchId = requestedBatch.BatchId.Value;

                if (!existingBatches.TryGetValue(batchId, out var existingBatch))
                    throw new DBConcurrencyException(
                        $"Batch {batchId} does not exist for this product.");

                await UpdateBatchAndStockAsync(
                    tenantId, productId, existingBatch,
                    requestedBatch, dbTransaction);
            }

            cancellationToken.ThrowIfCancellationRequested();

            await _transaction.CommitTransactionAsync();

            _logger.LogInformation(
                "Product and inventory updated. TenantId: {TenantId}, ProductId: {ProductId}.",
                tenantId, productId);

            return true;
        }
        catch (DBConcurrencyException ex)
        {
            await RollbackSafelyAsync("updating product inventory", productId);

            _logger.LogWarning(
                ex,
                "Concurrency conflict updating product inventory. TenantId: {TenantId}, ProductId: {ProductId}.",
                tenantId, productId);

            return false;
        }
        catch
        {
            await RollbackSafelyAsync("updating product inventory", productId);
            throw;
        }
    }

    private async Task UpdateMarginsAsync(
        Guid tenantId,
        string productId,
        MarginDataRequestDto request,
        IDbTransaction transaction)
    {
        var existingMargins = await _marginDataRepository.GetByProductAsync(
            tenantId, productId, transaction);

        if (existingMargins is null)
        {
            var newMargins = new MarginData
            {
                TenantId = tenantId,
                ProductId = productId,
                MarginAdmin = request.MarginAdmin ?? 0,
                MarginSalesman = request.MarginSalesman ?? 0,
                MarginDiamondRetailer = request.MarginDiamondRetailer ?? 0,
                MarginGoldRetailer = request.MarginGoldRetailer ?? 0,
                MarginSilverRetailer = request.MarginSilverRetailer ?? 0,
                MarginCustomer = request.MarginCustomer ?? 0
            };

            await _marginDataRepository.CreateAsync(newMargins, transaction);
            return;
        }

        ValidateRowVersion(request.RowVersion, "Margin");

        if (!VersionsMatch(existingMargins.RowVersion, request.RowVersion))
            throw new DBConcurrencyException(
                "Product margins were modified. Refresh and try again.");

        existingMargins.MarginAdmin =
            request.MarginAdmin ?? existingMargins.MarginAdmin;
        existingMargins.MarginSalesman =
            request.MarginSalesman ?? existingMargins.MarginSalesman;
        existingMargins.MarginDiamondRetailer =
            request.MarginDiamondRetailer ?? existingMargins.MarginDiamondRetailer;
        existingMargins.MarginGoldRetailer =
            request.MarginGoldRetailer ?? existingMargins.MarginGoldRetailer;
        existingMargins.MarginSilverRetailer =
            request.MarginSilverRetailer ?? existingMargins.MarginSilverRetailer;
        existingMargins.MarginCustomer =
            request.MarginCustomer ?? existingMargins.MarginCustomer;
        existingMargins.RowVersion = request.RowVersion;

        var updatedVersion = await _marginDataRepository.UpdateAsync(
            existingMargins, transaction);

        if (updatedVersion is null)
            throw new DBConcurrencyException(
                "Product margins were modified during the update.");
    }

    private async Task CreateBatchAndStockAsync(
        Guid tenantId,
        string productId,
        UpdateProductBatchInventoryRequestDto request,
        IDbTransaction transaction)
    {
        var batch = new Batch
        {
            TenantId = tenantId,
            ProductId = productId,
            ExpiryDate = request.ExpiryDate,
            PurchaseDate = request.PurchaseDate,
            Weight = request.Weight,
            Mrp = request.Mrp,
            CostPrice = request.CostPrice
        };

        var createdBatch = await _batchRepository.CreateAsync(batch, transaction);

        var stock = new Stock
        {
            TenantId = tenantId,
            ProductId = productId,
            BatchId = createdBatch.BatchId,
            AvailableQuantity = request.AvailableQuantity
        };

        var stockCreated = await _stocksRepository.CreateAsync(stock, transaction);

        if (stockCreated <= 0)
            throw new InvalidOperationException(
                "Stock record could not be created for the new batch.");
    }

    private async Task UpdateBatchAndStockAsync(
        Guid tenantId,
        string productId,
        Batch existingBatch,
        UpdateProductBatchInventoryRequestDto request,
        IDbTransaction transaction)
    {
        ValidateRowVersion(request.RowVersion, "Batch");

        if (!VersionsMatch(existingBatch.RowVersion, request.RowVersion))
            throw new DBConcurrencyException(
                $"Batch {existingBatch.BatchId} was modified. Refresh and try again.");

        existingBatch.ExpiryDate = request.ExpiryDate;
        existingBatch.PurchaseDate = request.PurchaseDate;
        existingBatch.Weight = request.Weight;
        existingBatch.Mrp = request.Mrp;
        existingBatch.CostPrice = request.CostPrice;
        existingBatch.RowVersion = request.RowVersion!;

        var updatedBatchVersion = await _batchRepository.UpdateAsync(
            existingBatch, transaction);

        if (updatedBatchVersion is null)
            throw new DBConcurrencyException(
                $"Batch {existingBatch.BatchId} was modified during the update.");

        var existingStock = await _stocksRepository.GetForUpdateAsync(
            tenantId, productId, existingBatch.BatchId, transaction);

        if (existingStock is null)
        {
            if (request.StockRowVersion is { Length: > 0 })
                throw new DBConcurrencyException(
                    "The stock record no longer exists. Refresh and try again.");

            var newStock = new Stock
            {
                TenantId = tenantId,
                ProductId = productId,
                BatchId = existingBatch.BatchId,
                AvailableQuantity = request.AvailableQuantity
            };

            var created = await _stocksRepository.CreateAsync(
                newStock, transaction);

            if (created <= 0)
                throw new InvalidOperationException("Stock record could not be created.");

            return;
        }

        ValidateRowVersion(request.StockRowVersion, "Stock");

        if (!VersionsMatch(existingStock.RowVersion, request.StockRowVersion))
            throw new DBConcurrencyException(
                $"Stock for batch {existingBatch.BatchId} was modified. Refresh and try again.");

        existingStock.AvailableQuantity = request.AvailableQuantity;

        var stockUpdated = await _stocksRepository.UpdateQuantityAsync(
            existingStock, transaction);

        if (!stockUpdated)
            throw new DBConcurrencyException(
                $"Stock for batch {existingBatch.BatchId} was modified during the update.");
    }

    #endregion

    #region Delete Product

    public async Task<bool> DeleteAsync(
        Guid tenantId,
        string productId,
        byte[] rowVersion,
        CancellationToken cancellationToken)
    {
        ValidateTenantAndProduct(tenantId, productId);
        ValidateRowVersion(rowVersion, "Product");

        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            await _transaction.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);

            var dbTransaction = GetCurrentTransaction();

            // Read the product within the same transaction.
            var product = await _productRepository.GetByIdAsync(
                tenantId, productId, dbTransaction);

            if (product is null || !product.IsActive)
                throw new DBConcurrencyException(
                    "Product does not exist or is already deleted.");

            if (!VersionsMatch(product.RowVersion, rowVersion))
                throw new DBConcurrencyException(
                    "Product was modified. Refresh and try again.");

            cancellationToken.ThrowIfCancellationRequested();

            // Soft-delete using the client's rowversion.
            var deleted = await _productRepository.DeleteAsync(
                tenantId, productId, rowVersion, dbTransaction);

            if (!deleted)
                throw new DBConcurrencyException(
                    "Product could not be deleted because it was modified.");

            cancellationToken.ThrowIfCancellationRequested();

            // Keep category count consistent with the product deletion.
            var categoryUpdated =
                await _categoryRepository.DecrementProductCountAsync(
                    tenantId, product.CategoryId, dbTransaction);

            if (!categoryUpdated)
                throw new InvalidOperationException(
                    "Product was soft-deleted, but its category count could not be updated. The transaction will be rolled back.");

            cancellationToken.ThrowIfCancellationRequested();

            await _transaction.CommitTransactionAsync();

            _logger.LogInformation(
                "Product {ProductId} soft-deleted for tenant {TenantId}.",
                productId, tenantId);

            return true;
        }
        catch (DBConcurrencyException ex)
        {
            await RollbackSafelyAsync("deleting product", productId);

            _logger.LogWarning(
                ex,
                "Product deletion concurrency conflict. TenantId: {TenantId}, ProductId: {ProductId}.",
                tenantId, productId);

            return false;
        }
        catch
        {
            await RollbackSafelyAsync("deleting product", productId);
            throw;
        }
    }

    #endregion

    #region Mapping And Validation

    private static void ApplyProductChanges(
        Product product,
        UpdateProductRequestDto request)
    {
        var defaultMetric = ParseMetric(request.DefaultMetric);
        var possibleMetrics = ParseMetrics(request.PossibleMetrics);

        if (!possibleMetrics.Contains(defaultMetric))
            possibleMetrics.Insert(0, defaultMetric);

        product.Name = request.Name.Trim();
        product.DefaultMetric = defaultMetric;
        product.PossibleMetrics = possibleMetrics;
        product.ImagePath = request.ImagePath;
        product.ReorderQuantity = request.ReorderQuantity;
        product.IsActive = request.IsActive;
        product.RowVersion = request.RowVersion;
    }

    private static void ValidateMargins(MarginDataRequestDto margins)
    {
        var values = new[]
        {
            margins.MarginAdmin,
            margins.MarginSalesman,
            margins.MarginDiamondRetailer,
            margins.MarginGoldRetailer,
            margins.MarginSilverRetailer,
            margins.MarginCustomer
        };

        if (values.Any(value =>
                value.HasValue && (value.Value < 0 || value.Value > 100)))
            throw new ArgumentException(
                "All product margins must be between 0 and 100.");
    }

    private static void ValidateBatches(
        IEnumerable<UpdateProductBatchInventoryRequestDto> batches)
    {
        foreach (var batch in batches)
        {
            if (batch.Weight < 0)
                throw new ArgumentException("Batch weight cannot be negative.");
            if (batch.Mrp < 0)
                throw new ArgumentException("Batch MRP cannot be negative.");
            if (batch.CostPrice < 0)
                throw new ArgumentException("Batch cost price cannot be negative.");
            if (batch.AvailableQuantity < 0)
                throw new ArgumentException("Available quantity cannot be negative.");
            if (batch.PurchaseDate == DateTime.MinValue)
                throw new ArgumentException("Batch purchase date is required.");
        }
    }

    private static void ValidateTenantAndCategory(
        Guid tenantId, Guid categoryId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant ID is required.");
        if (categoryId == Guid.Empty)
            throw new ArgumentException("Category ID is required.");
    }

    private static void ValidateTenantAndProduct(
        Guid tenantId, string productId)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant ID is required.");
        if (string.IsNullOrWhiteSpace(productId))
            throw new ArgumentException("Product ID is required.");
    }

    private static void ValidateProductName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Product name is required.");

        if (name.Trim().Length < 2 || name.Trim().Length > 200)
            throw new ArgumentException(
                "Product name must contain between 2 and 200 characters.");
    }

    private static void ValidateRowVersion(
        byte[]? rowVersion, string entityName)
    {
        if (rowVersion is null || rowVersion.Length == 0)
            throw new ArgumentException(
                $"{entityName} row version is required.");
    }

    private static bool VersionsMatch(
        byte[]? databaseVersion, byte[]? requestVersion)
    {
        return databaseVersion is { Length: > 0 } &&
               requestVersion is { Length: > 0 } &&
               databaseVersion.SequenceEqual(requestVersion);
    }

    private static MetricEnum ParseMetric(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            !Enum.TryParse(value.Trim(), true, out MetricEnum metric) ||
            !Enum.IsDefined(metric))
            throw new ArgumentException($"Invalid product metric: '{value}'.");

        return metric;
    }

    private static List<MetricEnum> ParseMetrics(IEnumerable<string>? values)
    {
        if (values is null)
            return [];

        return values
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(ParseMetric)
            .Distinct()
            .ToList();
    }

    #endregion

    #region Transaction Helpers

    private IDbTransaction GetCurrentTransaction()
    {
        return _transaction.CurrentTransaction
            ?? throw new InvalidOperationException(
                "No active database transaction is available.");
    }

    private async Task RollbackSafelyAsync(
        string operation, string productId)
    {
        if (_transaction.CurrentTransaction is null)
            return;

        try
        {
            await _transaction.RollbackTransactionAsync();
        }
        catch (Exception rollbackException)
        {
            _logger.LogError(
                rollbackException,
                "Rollback failed while {Operation}. ProductId: {ProductId}.",
                operation, productId);
        }
    }

    #endregion
}
