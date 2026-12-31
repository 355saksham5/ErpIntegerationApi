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
    private readonly IProductUnitConversionRepository _productUnitConversionRepository;
    private readonly ITransaction _transaction;
    private readonly ILogger<ProductService> _logger;

    public ProductService(
        IProductRepository productRepository,
        ICategoryService categoryService,
        ICategoryRepository categoryRepository,
        IMarginDataRepository marginDataRepository,
        IBatchRepository batchRepository,
        IStocksRepository stocksRepository,
        IProductUnitConversionRepository productUnitConversionRepository,
        ITransaction transaction,
        ILogger<ProductService> logger)
    {
        _productRepository = productRepository;
        _categoryService = categoryService;
        _categoryRepository = categoryRepository;
        _marginDataRepository = marginDataRepository;
        _batchRepository = batchRepository;
        _stocksRepository = stocksRepository;
        _productUnitConversionRepository = productUnitConversionRepository;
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

        var conversions = NormalizeAndValidateConversions(
            request.UnitConversions, defaultMetric, possibleMetrics);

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

            await ReplaceProductConversionsAsync(
                tenantId, productId, conversions, dbTransaction, cancellationToken);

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

        try
        {
            await _transaction.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);

            var dbTransaction = GetCurrentTransaction();
            var existingProduct = await _productRepository.GetByIdAsync(
                tenantId, productId, dbTransaction);

            if (existingProduct is null ||
                !VersionsMatch(existingProduct.RowVersion, request.RowVersion))
            {
                throw new DBConcurrencyException(
                    "Product was modified or could not be found. Refresh and try again.");
            }

            var oldDefaultMetric = existingProduct.DefaultMetric;
            var defaultMetric = ParseMetric(request.DefaultMetric);
            var possibleMetrics = ParseMetrics(request.PossibleMetrics);
            if (!possibleMetrics.Contains(defaultMetric))
                possibleMetrics.Insert(0, defaultMetric);

            var existingConversions = (await _productUnitConversionRepository
                .GetByProductAsync(tenantId, productId, dbTransaction)).ToList();

            // Keep this product's own relationships when the client omits them.
            // A supplied empty list explicitly removes all relationships.
            var conversions = request.UnitConversions is null
                ? existingConversions
                : NormalizeAndValidateConversions(
                    request.UnitConversions, defaultMetric, possibleMetrics);

            var convertedReorderQuantity = ConvertProductQuantityIfMetricChanged(
                existingProduct.ReorderQuantity,
                oldDefaultMetric,
                defaultMetric,
                conversions);

            if (oldDefaultMetric != defaultMetric)
            {
                await MigrateAllProductStockAsync(
                    tenantId, productId, oldDefaultMetric, defaultMetric,
                    conversions, dbTransaction, cancellationToken);
            }

            ApplyProductChanges(existingProduct, request);
            existingProduct.ReorderQuantity = convertedReorderQuantity;

            var updated = await _productRepository.UpdateAsync(
                existingProduct, dbTransaction);

            if (!updated)
                throw new DBConcurrencyException(
                    "Product update failed because the product was modified.");

            if (request.UnitConversions is not null)
            {
                await ReplaceProductConversionsAsync(
                    tenantId, productId, conversions, dbTransaction, cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            await _transaction.CommitTransactionAsync(cancellationToken);

            _logger.LogInformation(
                "Product {ProductId} updated for tenant {TenantId}.",
                productId, tenantId);

            return true;
        }
        catch (DBConcurrencyException ex)
        {
            await RollbackSafelyAsync("updating product", productId);
            _logger.LogWarning(
                ex,
                "Product update concurrency conflict. TenantId: {TenantId}, ProductId: {ProductId}.",
                tenantId, productId);
            return false;
        }
        catch
        {
            await RollbackSafelyAsync("updating product", productId);
            throw;
        }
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

        var requestedDefaultMetric = ParseMetric(request.Product.DefaultMetric);
        var requestedPossibleMetrics = ParseMetrics(request.Product.PossibleMetrics);
        if (!requestedPossibleMetrics.Contains(requestedDefaultMetric))
            requestedPossibleMetrics.Insert(0, requestedDefaultMetric);

        // Preserve existing conversions when an older client omits this field.
        // An explicitly supplied empty list means remove all conversions.
        var requestedConversions = request.Product.UnitConversions is null
            ? null
            : NormalizeAndValidateConversions(
                request.Product.UnitConversions,
                requestedDefaultMetric,
                requestedPossibleMetrics);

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

            var oldDefaultMetric = existingProduct.DefaultMetric;

            var existingConversions = (await _productUnitConversionRepository
                .GetByProductAsync(tenantId, productId, dbTransaction)).ToList();

            var effectiveConversions = requestedConversions is null
                ? existingConversions
                : requestedConversions;

            var convertedReorderQuantity = ConvertProductQuantityIfMetricChanged(
                existingProduct.ReorderQuantity,
                oldDefaultMetric,
                requestedDefaultMetric,
                effectiveConversions);

            ApplyProductChanges(existingProduct, request.Product);
            existingProduct.ReorderQuantity = convertedReorderQuantity;

            var productUpdated = await _productRepository.UpdateAsync(
                existingProduct, dbTransaction);

            if (!productUpdated)
                throw new DBConcurrencyException(
                    "Product update failed because the product was modified.");

            if (requestedConversions is not null)
            {
                await ReplaceProductConversionsAsync(
                    tenantId, productId, requestedConversions,
                    dbTransaction, cancellationToken);
            }

            await UpdateMarginsAsync(
                tenantId, productId, request.Margins, dbTransaction);

            cancellationToken.ThrowIfCancellationRequested();

            var existingBatches = (
                await _batchRepository.GetByProductAsync(
                    tenantId, productId, dbTransaction))
                .ToDictionary(batch => batch.BatchId);

            var submittedExistingBatchIds = requestedBatches
                .Where(batch => batch.BatchId.HasValue &&
                                batch.BatchId.Value != Guid.Empty)
                .Select(batch => batch.BatchId!.Value)
                .ToHashSet();

            foreach (var requestedBatch in requestedBatches)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!requestedBatch.BatchId.HasValue ||
                    requestedBatch.BatchId.Value == Guid.Empty)
                {
                    // New quantities are entered in the newly selected default metric.
                    await CreateBatchAndStockAsync(
                        tenantId, productId, requestedBatch, dbTransaction);
                    continue;
                }

                var batchId = requestedBatch.BatchId.Value;

                if (!existingBatches.TryGetValue(batchId, out var existingBatch))
                    throw new DBConcurrencyException(
                        $"Batch {batchId} does not exist for this product.");

                var batchRequest = requestedBatch;

                if (oldDefaultMetric != requestedDefaultMetric)
                {
                    // Existing quantities were loaded before the metric change,
                    // so convert them from the previous default metric.
                    batchRequest = CloneBatchRequestWithQuantity(
                        requestedBatch,
                        ProductMetricConversionCalculator.ConvertQuantity(
                            requestedBatch.AvailableQuantity,
                            oldDefaultMetric,
                            requestedDefaultMetric,
                            effectiveConversions));
                }

                await UpdateBatchAndStockAsync(
                    tenantId, productId, existingBatch,
                    batchRequest, dbTransaction);
            }

            // Migrate stocks for batches not included in the submitted edit.
            if (oldDefaultMetric != requestedDefaultMetric)
            {
                await MigrateUnsubmittedProductStockAsync(
                    tenantId, productId, submittedExistingBatchIds,
                    oldDefaultMetric, requestedDefaultMetric,
                    effectiveConversions, dbTransaction, cancellationToken);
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

    private static UpdateProductBatchInventoryRequestDto CloneBatchRequestWithQuantity(
        UpdateProductBatchInventoryRequestDto source,
        decimal availableQuantity)
    {
        return new UpdateProductBatchInventoryRequestDto
        {
            BatchId = source.BatchId,
            ExpiryDate = source.ExpiryDate,
            PurchaseDate = source.PurchaseDate,
            Weight = source.Weight,
            Mrp = source.Mrp,
            CostPrice = source.CostPrice,
            AvailableQuantity = availableQuantity,
            RowVersion = source.RowVersion,
            StockRowVersion = source.StockRowVersion
        };
    }

    private static decimal ConvertProductQuantityIfMetricChanged(
        decimal quantity,
        MetricEnum oldDefaultMetric,
        MetricEnum newDefaultMetric,
        IReadOnlyCollection<ProductUnitConversion> conversions)
    {
        if (oldDefaultMetric == newDefaultMetric)
            return quantity;

        return ProductMetricConversionCalculator.ConvertQuantity(
            quantity, oldDefaultMetric, newDefaultMetric, conversions);
    }

    private async Task MigrateAllProductStockAsync(
        Guid tenantId,
        string productId,
        MetricEnum oldDefaultMetric,
        MetricEnum newDefaultMetric,
        IReadOnlyCollection<ProductUnitConversion> conversions,
        IDbTransaction transaction,
        CancellationToken cancellationToken)
    {
        var stocks = (await _stocksRepository.GetByProductAsync(
            tenantId, productId, transaction)).ToList();

        foreach (var snapshot in stocks)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var stock = await _stocksRepository.GetForUpdateAsync(
                tenantId, productId, snapshot.BatchId, transaction);

            if (stock is null)
                throw new DBConcurrencyException(
                    $"Stock for batch {snapshot.BatchId} no longer exists. Refresh and try again.");

            stock.AvailableQuantity = ProductMetricConversionCalculator.ConvertQuantity(
                stock.AvailableQuantity, oldDefaultMetric, newDefaultMetric, conversions);

            if (!await _stocksRepository.UpdateQuantityAsync(stock, transaction))
                throw new DBConcurrencyException(
                    $"Stock for batch {stock.BatchId} changed during metric migration. Refresh and try again.");
        }
    }

    private async Task MigrateUnsubmittedProductStockAsync(
        Guid tenantId,
        string productId,
        IReadOnlySet<Guid> submittedBatchIds,
        MetricEnum oldDefaultMetric,
        MetricEnum newDefaultMetric,
        IReadOnlyCollection<ProductUnitConversion> conversions,
        IDbTransaction transaction,
        CancellationToken cancellationToken)
    {
        var stocks = (await _stocksRepository.GetByProductAsync(
            tenantId, productId, transaction)).ToList();

        foreach (var snapshot in stocks)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (submittedBatchIds.Contains(snapshot.BatchId))
                continue;

            var stock = await _stocksRepository.GetForUpdateAsync(
                tenantId, productId, snapshot.BatchId, transaction);

            if (stock is null)
                throw new DBConcurrencyException(
                    $"Stock for batch {snapshot.BatchId} no longer exists. Refresh and try again.");

            stock.AvailableQuantity = ProductMetricConversionCalculator.ConvertQuantity(
                stock.AvailableQuantity, oldDefaultMetric, newDefaultMetric, conversions);

            if (!await _stocksRepository.UpdateQuantityAsync(stock, transaction))
                throw new DBConcurrencyException(
                    $"Stock for batch {stock.BatchId} changed during metric migration. Refresh and try again.");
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

    #region Product Unit Conversion Retrieval

    public async Task<IReadOnlyList<ProductUnitConversionDto>> GetUnitConversionsAsync(
        Guid tenantId,
        string productId,
        CancellationToken cancellationToken)
    {
        ValidateTenantAndProduct(tenantId, productId);
        cancellationToken.ThrowIfCancellationRequested();

        var conversions = await _productUnitConversionRepository.GetByProductAsync(
            tenantId, productId);

        cancellationToken.ThrowIfCancellationRequested();

        return conversions
            .OrderBy(conversion => conversion.FromMetric)
            .ThenBy(conversion => conversion.ToMetric)
            .Select(conversion => new ProductUnitConversionDto
            {
                FromMetric = conversion.FromMetric.ToString(),
                ToMetric = conversion.ToMetric.ToString(),
                ConversionRate = conversion.ConversionRate
            })
            .ToList();
    }

    #endregion

    #region Product Unit Conversions

    private static List<ProductUnitConversion> NormalizeAndValidateConversions(
        IEnumerable<ProductUnitConversionDto>? requestedConversions,
        MetricEnum defaultMetric,
        IReadOnlyCollection<MetricEnum> possibleMetrics)
    {
        var conversions = (requestedConversions ?? [])
            .Select(item =>
            {
                ArgumentNullException.ThrowIfNull(item);
                var fromMetric = ParseMetric(item.FromMetric);
                var toMetric = ParseMetric(item.ToMetric);

                if (fromMetric == toMetric)
                    throw new ArgumentException(
                        "A metric cannot be converted to itself.");

                if (item.ConversionRate <= 0)
                    throw new ArgumentException(
                        "Metric conversion rates must be greater than zero.");

                if (item.ConversionRate > 999999999999.999999m)
                    throw new ArgumentException(
                        "Metric conversion rate exceeds the supported range.");

                if (!possibleMetrics.Contains(fromMetric) ||
                    !possibleMetrics.Contains(toMetric))
                    throw new ArgumentException(
                        "Every conversion metric must be included in PossibleMetrics.");

                return new ProductUnitConversion
                {
                    FromMetric = fromMetric,
                    ToMetric = toMetric,
                    ConversionRate = item.ConversionRate
                };
            })
            .ToList();

        var duplicatePairs = conversions
            .GroupBy(x => (x.FromMetric, x.ToMetric))
            .Any(group => group.Count() > 1);

        if (duplicatePairs)
            throw new ArgumentException(
                "Duplicate metric conversion relationships are not allowed.");

        // Reject contradictory paths/cycles while allowing conversions to be
        // entered through any connected unit (not only the default metric).
        ValidateConversionGraph(conversions, possibleMetrics);

        // A product may have additional possible metrics without a known rate.
        // They remain selectable only where the existing workflow permits it;
        // no conversion is invented for them.
        return conversions;
    }

    private static void ValidateConversionGraph(
        IReadOnlyCollection<ProductUnitConversion> conversions,
        IReadOnlyCollection<MetricEnum> possibleMetrics)
    {
        var graph = new Dictionary<MetricEnum, List<(MetricEnum Metric, decimal Rate)>>();

        foreach (var metric in possibleMetrics)
            graph[metric] = [];

        foreach (var conversion in conversions)
        {
            graph[conversion.FromMetric].Add(
                (conversion.ToMetric, conversion.ConversionRate));
            graph[conversion.ToMetric].Add(
                (conversion.FromMetric, 1m / conversion.ConversionRate));
        }

        var factors = new Dictionary<MetricEnum, decimal>();
        const decimal tolerance = 0.000001m;

        foreach (var startMetric in possibleMetrics)
        {
            if (factors.ContainsKey(startMetric))
                continue;

            factors[startMetric] = 1m;
            var queue = new Queue<MetricEnum>();
            queue.Enqueue(startMetric);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var edge in graph[current])
                {
                    var expectedFactor = factors[current] * edge.Rate;
                    if (factors.TryGetValue(edge.Metric, out var knownFactor))
                    {
                        var difference = Math.Abs(knownFactor - expectedFactor);
                        var scale = Math.Max(1m, Math.Abs(knownFactor));
                        if (difference > tolerance * scale)
                            throw new ArgumentException(
                                "Metric conversions contain contradictory rates. Please review the conversion relationships.");
                        continue;
                    }

                    factors[edge.Metric] = expectedFactor;
                    queue.Enqueue(edge.Metric);
                }
            }
        }
    }

    private async Task ReplaceProductConversionsAsync(
        Guid tenantId,
        string productId,
        IReadOnlyCollection<ProductUnitConversion> requestedConversions,
        IDbTransaction transaction,
        CancellationToken cancellationToken)
    {
        var existingConversions = (await _productUnitConversionRepository
            .GetByProductAsync(tenantId, productId, transaction))
            .ToList();

        // Preserve IDs for unchanged relationships and update their rates.
        foreach (var existing in existingConversions)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var replacement = requestedConversions.FirstOrDefault(x =>
                x.FromMetric == existing.FromMetric &&
                x.ToMetric == existing.ToMetric);

            if (replacement is null)
            {
                var deleted = await _productUnitConversionRepository.DeleteAsync(
                    tenantId, productId, existing.Id, transaction);
                if (!deleted)
                    throw new DBConcurrencyException(
                        "A product metric conversion could not be removed because it changed. Refresh and try again.");
                continue;
            }

            existing.ConversionRate = replacement.ConversionRate;
            var updated = await _productUnitConversionRepository.UpdateAsync(
                existing, transaction);
            if (!updated)
                throw new DBConcurrencyException(
                    "A product metric conversion could not be updated. Refresh and try again.");
        }

        var existingKeys = existingConversions
            .Select(x => (x.FromMetric, x.ToMetric))
            .ToHashSet();

        foreach (var requested in requestedConversions)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (existingKeys.Contains((requested.FromMetric, requested.ToMetric)))
                continue;

            requested.TenantId = tenantId;
            requested.ProductId = productId;
            await _productUnitConversionRepository.CreateAsync(
                requested, transaction);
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

        // Conversion definitions are validated and persisted by the caller
        // inside the same transaction as the product update.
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
