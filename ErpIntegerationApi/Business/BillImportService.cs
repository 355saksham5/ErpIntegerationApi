using System.Data;
using System.Text.Json;
using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;
using ErpIntegerationApi.Models.Internal;
using ErpIntegerationApi.Repository;

namespace ErpIntegerationApi.Business;

public sealed class BillImportService : IBillImportService
{
    private readonly IBillDocumentExtractor _extractor;
    private readonly IBillProductMatcher _matcher;
    private readonly IProductRepository _productRepository;
    private readonly IProductUnitConversionRepository _unitConversionRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly IBatchRepository _batchRepository;
    private readonly IStocksRepository _stocksRepository;
    private readonly IMarginDataRepository _marginDataRepository;
    private readonly IBillImportDraftRepository _draftRepository;
    private readonly ITenantContext _tenantContext;
    private readonly ITransaction _transaction;
    private readonly ILogger<BillImportService> _logger;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public BillImportService(
        IBillDocumentExtractor extractor,
        IBillProductMatcher matcher,
        IProductRepository productRepository,
        IProductUnitConversionRepository unitConversionRepository,
        ICategoryRepository categoryRepository,
        IBatchRepository batchRepository,
        IStocksRepository stocksRepository,
        IMarginDataRepository marginDataRepository,
        IBillImportDraftRepository draftRepository,
        ITenantContext tenantContext,
        ITransaction transaction,
        ILogger<BillImportService> logger)
    {
        _extractor = extractor;
        _matcher = matcher;
        _productRepository = productRepository;
        _unitConversionRepository = unitConversionRepository;
        _categoryRepository = categoryRepository;
        _batchRepository = batchRepository;
        _stocksRepository = stocksRepository;
        _marginDataRepository = marginDataRepository;
        _draftRepository = draftRepository;
        _tenantContext = tenantContext;
        _transaction = transaction;
        _logger = logger;
    }

    #region Create Preview

    public async Task<BillImportPreviewDto> CreatePreviewAsync(
        Stream document,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (!document.CanRead)
            throw new ArgumentException(
                "The uploaded document cannot be read.",
                nameof(document));

        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("A file name is required.");

        if (string.IsNullOrWhiteSpace(contentType))
            throw new ArgumentException("A content type is required.");

        var tenantId = _tenantContext.TenantId;
        var tenantUserId = _tenantContext.TenantUserId;

        var extraction = await _extractor.ExtractAsync(
            document,
            fileName,
            contentType,
            cancellationToken);

        if (extraction.Items == null || extraction.Items.Count == 0)
            throw new InvalidOperationException(
                "No invoice items could be extracted from the document.");

        var products = (await _productRepository.GetAllAsync(tenantId))
            .Where(p => p.TenantId == tenantId && p.IsActive)
            .ToList();

        var categories = (await _categoryRepository.GetAllAsync(tenantId))
            .Where(c => c.TenantId == tenantId)
            .ToList();

        var categoryLookup = categories.ToDictionary(
            c => c.CategoryId,
            c => c.Name);

        var candidateLookup =
            new Dictionary<string, Product>(StringComparer.Ordinal);

        var candidates = new List<BillProductMatchCandidateDto>();

        for (var i = 0; i < products.Count; i++)
        {
            var product = products[i];
            var candidateKey = $"PRODUCT_{i + 1:D6}";

            candidateLookup.Add(candidateKey, product);

            var list = product.PossibleMetrics.Select(metric => metric.ToString()).ToList();

            candidates.Add(new BillProductMatchCandidateDto
            {
                CandidateKey = candidateKey,
                ProductId = product.ProductId,
                ProductName = product.Name,
                DefaultMetric = product.DefaultMetric.ToString(),
                PossibleMetrics = list,
                CategoryId = product.CategoryId,
                CategoryName = categoryLookup.GetValueOrDefault(product.CategoryId)
            });
        }

        var matches = await _matcher.MatchAsync(
            extraction.Items,
            candidates,
            cancellationToken);

        var matchLookup = matches
            .Where(m =>
                m.InvoiceLineIndex >= 0 &&
                m.InvoiceLineIndex < extraction.Items.Count)
            .GroupBy(m => m.InvoiceLineIndex)
            .ToDictionary(g => g.Key, g => g.First());

        var preview = new BillImportPreviewDto
        {
            FileName = fileName,
            DocumentContext = extraction.DocumentContext ?? new BillDocumentContextDto(),
            InvoiceLines =
            [
                .. extraction.Items.Select((line, index) =>
                    new BillImportInvoiceLineDto
                    {
                        LineNumber = line.LineNumber > 0 ? line.LineNumber : index + 1,
                        ProductName = line.ProductName,
                        Quantity = line.Quantity,
                        Unit = line.Unit,
                        PurchaseDate = line.PurchaseDate,
                        ExpiryDate = line.ExpiryDate,
                        Weight = line.Weight,
                        WeightUnit = line.WeightUnit,
                        CategoryName = line.CategoryName,
                        CategoryConfidence = line.CategoryConfidence,
                        CategoryEvidence = line.CategoryEvidence,
                        Mrp = line.Mrp,
                        CostPrice = line.CostPrice,
                        Warnings = line.Warnings.ToList()
                    })
            ]
        };

        foreach (var warning in extraction.ExtractionWarnings)
        {
            if (!string.IsNullOrWhiteSpace(warning))
            {
                preview.ValidationMessages.Add(new BillImportValidationMessageDto
                {
                    Code = "DOCUMENT_EXTRACTION_WARNING",
                    Severity = "Warning",
                    Field = "Document",
                    Message = warning.Trim()
                });
            }
        }


        var existingProductLookup =
            new Dictionary<string, BillImportExistingProductDto>(
                StringComparer.Ordinal);

        var runningStockLookup =
            new Dictionary<string, decimal>(StringComparer.Ordinal);

        for (var index = 0; index < extraction.Items.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var line = extraction.Items[index];

            matchLookup.TryGetValue(index, out var match);

            Product? matchedProduct = null;

            if (match != null &&
                string.Equals(
                    match.MatchStatus,
                    "Matched",
                    StringComparison.OrdinalIgnoreCase) &&
                !string.IsNullOrWhiteSpace(match.SuggestedCandidateKey))
            {
                candidateLookup.TryGetValue(
                    match.SuggestedCandidateKey,
                    out matchedProduct);
            }

            if (matchedProduct == null)
            {
                AddNewProductPreview(
                    preview,
                    line,
                    match,
                    index,
                    candidateLookup,
                    categories);
                continue;
            }

            var productId = matchedProduct.ProductId;

            if (!runningStockLookup.TryGetValue(
                    productId,
                    out var currentStock))
            {
                var stocks = await _stocksRepository.GetByProductAsync(
                    tenantId,
                    productId);

                currentStock = stocks
                    .Where(s =>
                        s.TenantId == tenantId &&
                        s.ProductId == productId)
                    .Sum(s => s.AvailableQuantity);

                runningStockLookup[productId] = currentStock;
            }

            if (!existingProductLookup.TryGetValue(
                    productId,
                    out var existingPreview))
            {
                var existingMargins =
                    await _marginDataRepository.GetByProductAsync(
                        tenantId,
                        productId);

                existingPreview = new BillImportExistingProductDto
                {
                    ItemId = Guid.NewGuid(),
                    ProductId = productId,
                    ProductName = matchedProduct.Name,
                    DefaultMetric = matchedProduct.DefaultMetric.ToString(),
                    PossibleMetrics = matchedProduct.PossibleMetrics
                        .Select(metric => metric.ToString())
                        .Distinct(StringComparer.Ordinal)
                        .ToList(),
                    MatchStatus = match?.MatchStatus ?? "Matched",
                    MatchConfidence = match?.Confidence,
                    MatchReason = match?.MatchReason,
                    MatchAlternatives = MapMatchAlternatives(match, candidateLookup),
                    Margins = MapMargins(existingMargins)
                };

                existingProductLookup.Add(productId, existingPreview);
                preview.ExistingProducts.Add(existingPreview);
            }
            else if (match != null &&
                     match.MatchStatus == "NeedsReview")
            {
                existingPreview.MatchStatus = "NeedsReview";
            }

            var invoiceQuantity = line.Quantity;
            var invoiceMetric = ParseRequiredMetric(line.Unit, line.LineNumber > 0 ? line.LineNumber : index + 1);
            var productConversions = await _unitConversionRepository.GetByProductAsync(
                tenantId,
                productId);
            decimal conversionRate = 0m;
            decimal stockQuantity = 0m;
            var conversionStatus = "NotRequired";
            string? conversionWarning = null;

            if (invoiceMetric == matchedProduct.DefaultMetric)
            {
                conversionRate = 1m;
                stockQuantity = invoiceQuantity;
            }
            else
            {
                try
                {
                    conversionRate = GetRateToDefaultMetric(
                        matchedProduct.DefaultMetric,
                        invoiceMetric,
                        productConversions);

                    stockQuantity = ProductMetricConversionCalculator.ConvertQuantity(
                        invoiceQuantity,
                        invoiceMetric,
                        matchedProduct.DefaultMetric,
                        productConversions);
                    conversionStatus = "Verified";
                }
                catch (InvalidOperationException)
                {
                    // Keep the preview available so the admin can resolve the
                    // missing product conversion. Never estimate stock quantity.
                    conversionStatus = "RequiresReview";
                    conversionWarning =
                        $"No configured conversion exists from '{invoiceMetric}' to the product inventory metric '{matchedProduct.DefaultMetric}'. Configure a valid product conversion before confirming this import.";
                }
                catch (OverflowException)
                {
                    conversionStatus = "RequiresReview";
                    conversionWarning =
                        $"The conversion from '{invoiceMetric}' to '{matchedProduct.DefaultMetric}' produced a quantity outside the supported range. Review the quantity and conversion before confirming.";
                }
            }

            var beforeStock = runningStockLookup[productId];
            var afterStock = beforeStock + stockQuantity;

            // Every invoice batch is created as a new batch.
            // Existing batches are never guessed or overwritten.
            var batchPreview = new BillImportExistingBatchDto
            {
                ItemId = Guid.NewGuid(),
                ExistingBatchId = null,
                IsNewBatch = true,
                InvoiceLineNumber = line.LineNumber > 0 ? line.LineNumber : index + 1,
                InvoiceProductName = line.ProductName,

                BeforeStockQuantity = beforeStock,
                InvoiceQuantity = invoiceQuantity,
                InvoiceMetric = invoiceMetric.ToString(),
                InventoryMetric = matchedProduct.DefaultMetric.ToString(),
                ConversionRateToInventoryMetric = conversionRate,
                ConvertedQuantity = stockQuantity,
                ConversionStatus = conversionStatus,
                AfterStockQuantity = afterStock,

                InvoicePurchaseDate = line.PurchaseDate,
                AfterPurchaseDate = line.PurchaseDate,

                InvoiceExpiryDate = line.ExpiryDate,
                AfterExpiryDate = line.ExpiryDate,

                InvoiceWeight = line.Weight,
                AfterWeight = line.Weight,
                WeightUnit = line.WeightUnit,

                InvoiceMrp = line.Mrp,
                AfterMrp = line.Mrp,

                InvoiceCostPrice = line.CostPrice,
                AfterCostPrice = line.CostPrice
            };

            batchPreview.ValidationMessages.AddRange(
                ValidateExtractedInvoiceLine(line, index));

            if (!string.IsNullOrWhiteSpace(conversionWarning))
            {
                batchPreview.ValidationMessages.Add(new BillImportValidationMessageDto
                {
                    Code = "UNIT_CONVERSION_REQUIRED",
                    Severity = "Error",
                    Field = "InvoiceMetric",
                    Message = conversionWarning
                });
            }

            existingPreview.Batches.Add(batchPreview);

            // Do not inflate running stock when the invoice metric cannot be
            // converted to the product's inventory metric.
            runningStockLookup[productId] = afterStock;

        }

        preview.Summary.TotalInvoiceItems = extraction.Items.Count;
        preview.Summary.ExistingProducts = preview.ExistingProducts.Count;
        preview.Summary.NewProducts = preview.NewProducts.Count;

        preview.Summary.NewBatches = preview.ExistingProducts
            .SelectMany(p => p.Batches)
            .Count(b => b.IsNewBatch);

        preview.Summary.UpdatedBatches = 0;

        preview.Summary.ItemsNeedingReview =
            preview.ExistingProducts.Count(p =>
                p.MatchStatus == "NeedsReview") +
            preview.NewProducts.Count(p =>
                p.ValidationMessages.Any(v =>
                    v.Code == "PRODUCT_MATCH_REVIEW"));

        preview.Summary.ValidationErrors =
            CountMessages(preview, "Error");

        preview.Summary.ValidationWarnings =
            CountMessages(preview, "Warning");

        var importId = Guid.NewGuid();
        preview.ImportId = importId;

        var draft = new BillImportDraft
        {
            ImportDraftId = importId,
            TenantId = tenantId,
            TenantUserId = tenantUserId,
            OriginalFileName = fileName,
            ContentType = contentType,
            ExtractionJson = JsonSerializer.Serialize(
                extraction, JsonOptions),
            MatchingJson = JsonSerializer.Serialize(
                matches, JsonOptions),
            PreviewJson = JsonSerializer.Serialize(
                preview, JsonOptions),
            Status = BillImportDraftStatus.Pending,
            ExpiresAt = DateTime.UtcNow.AddHours(24)
        };

        await _draftRepository.CreateAsync(draft);

        _logger.LogInformation(
            "Created supplier bill import draft {ImportId} for tenant {TenantId}.",
            importId,
            tenantId);

        return preview;
    }

    #endregion

    #region Get Preview

    public async Task<BillImportPreviewDto?> GetPreviewAsync(
        Guid importDraftId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (importDraftId == Guid.Empty)
            throw new ArgumentException("A valid import ID is required.");

        var draft = await _draftRepository.GetByIdAsync(
            _tenantContext.TenantId,
            importDraftId);

        if (draft == null ||
            draft.Status != BillImportDraftStatus.Pending ||
            draft.ExpiresAt <= DateTime.UtcNow)
        {
            return null;
        }

        return JsonSerializer.Deserialize<BillImportPreviewDto>(
            draft.PreviewJson,
            JsonOptions);
    }

    #endregion

    #region Confirm Import

    public async Task<bool> ConfirmImportAsync(
        Guid importDraftId,
        ConfirmBillImportRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var tenantId = _tenantContext.TenantId;

        if (importDraftId == Guid.Empty)
            throw new ArgumentException("A valid import ID is required.");

        if (request.ImportId != importDraftId)
            throw new ArgumentException(
                "The import ID does not match the confirmation request.");

        ValidateConfirmationRequest(request);

        try
        {
            await _transaction.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken);

            var dbTransaction = GetCurrentTransaction();

            var draft = await _draftRepository.GetByIdAsync(
                tenantId,
                importDraftId,
                dbTransaction);

            if (draft == null ||
                draft.Status != BillImportDraftStatus.Pending ||
                draft.ExpiresAt <= DateTime.UtcNow)
            {
                await RollbackSafelyAsync(importDraftId);
                return false;
            }

            var savedPreview =
                JsonSerializer.Deserialize<BillImportPreviewDto>(
                    draft.PreviewJson,
                    JsonOptions);

            if (savedPreview == null)
                throw new InvalidOperationException(
                    "The saved import preview could not be read.");

            ValidateSubmittedItems(savedPreview, request);

            cancellationToken.ThrowIfCancellationRequested();

            // Existing products.
            foreach (var submittedProduct in request.ExistingProducts)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var savedProduct = savedPreview.ExistingProducts
                    .Single(p => p.ItemId == submittedProduct.ItemId);

                if (!string.Equals(
                        savedProduct.ProductId,
                        submittedProduct.ProductId,
                        StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        "The submitted product does not match the saved preview.");
                }

                var existingProduct =
                    await _productRepository.GetByIdAsync(
                        tenantId,
                        savedProduct.ProductId,
                        dbTransaction);

                if (existingProduct == null || !existingProduct.IsActive)
                    throw new InvalidOperationException(
                        $"Product '{savedProduct.ProductName}' no longer exists or is inactive.");

                ValidateSubmittedBatches(
                    savedProduct,
                    submittedProduct);

                // Admin-approved conversion rules are persisted before batch
                // quantities are recalculated, within this import transaction.
                await ApplyAdminApprovedConversionsAsync(
                    tenantId,
                    existingProduct,
                    submittedProduct.PossibleMetrics,
                    submittedProduct.UnitConversions,
                    dbTransaction);

                // Supplier onboarding never changes margins on an existing product.
                // Existing margins are loaded for review only and remain untouched.

                // Revalidate stock against the preview snapshot.
                await ValidateCurrentProductStockAsync(
                    tenantId,
                    savedProduct,
                    dbTransaction);

                foreach (var submittedBatch in submittedProduct.Batches)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    if (submittedBatch.ExistingBatchId.HasValue)
                    {
                        throw new InvalidOperationException(
                            "Existing batch updates are not supported in supplier bill import.");
                    }

                    ValidateBatchValues(
                        submittedBatch.InvoiceQuantity,
                        submittedBatch.PurchaseDate,
                        submittedBatch.ExpiryDate,
                        submittedBatch.Weight,
                        submittedBatch.Mrp,
                        submittedBatch.CostPrice);

                    var savedBatch = savedProduct.Batches.Single(
                        b => b.ItemId == submittedBatch.ItemId);
                    ValidateSubmittedInvoiceMetric(
                        savedBatch.InvoiceMetric,
                        submittedBatch.InvoiceMetric);

                    await CreateBatchAndStockAsync(
                        tenantId,
                        existingProduct,
                        submittedBatch,
                        dbTransaction);
                }
            }

            // New products.
            foreach (var submittedProduct in request.NewProducts)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var savedNewProduct = savedPreview.NewProducts
                    .Single(p => p.ItemId == submittedProduct.ItemId);

                if (string.Equals(
                        submittedProduct.Resolution,
                        "ExistingProduct",
                        StringComparison.OrdinalIgnoreCase))
                {
                    var allowedProductIds = new HashSet<string>(StringComparer.Ordinal)
                    {
                        savedNewProduct.SuggestedProductId ?? string.Empty
                    };

                    foreach (var alternative in savedNewProduct.MatchAlternatives)
                        allowedProductIds.Add(alternative.ProductId);

                    allowedProductIds.Remove(string.Empty);

                    if (string.IsNullOrWhiteSpace(submittedProduct.SelectedProductId) ||
                        !allowedProductIds.Contains(submittedProduct.SelectedProductId))
                    {
                        throw new InvalidOperationException(
                            "The selected existing product was not part of the saved matching suggestions. Generate a new preview before selecting another product.");
                    }

                    var selectedExistingProduct =
                        await _productRepository.GetByIdAsync(
                            tenantId,
                            submittedProduct.SelectedProductId,
                            dbTransaction);

                    if (selectedExistingProduct == null || !selectedExistingProduct.IsActive)
                        throw new InvalidOperationException(
                            "The selected existing product no longer exists or is inactive.");

                    ValidateSubmittedInvoiceMetric(
                        savedNewProduct.InitialMetric,
                        submittedProduct.InitialMetric);

                    ValidateBatchValues(
                        submittedProduct.InitialQuantity,
                        submittedProduct.PurchaseDate,
                        submittedProduct.ExpiryDate,
                        submittedProduct.Weight,
                        submittedProduct.Mrp,
                        submittedProduct.CostPrice);

                    var mappedBatch = new ConfirmBatchImportDto
                    {
                        ItemId = submittedProduct.ItemId,
                        InvoiceQuantity = submittedProduct.InitialQuantity,
                        InvoiceMetric = submittedProduct.InitialMetric,
                        PurchaseDate = submittedProduct.PurchaseDate,
                        ExpiryDate = submittedProduct.ExpiryDate,
                        Weight = submittedProduct.Weight,
                        Mrp = submittedProduct.Mrp,
                        CostPrice = submittedProduct.CostPrice
                    };

                    // A line initially suggested as a new product may be
                    // resolved to an existing product by the admin. Apply any
                    // explicitly approved conversions to that selected product.
                    await ApplyAdminApprovedConversionsAsync(
                        tenantId,
                        selectedExistingProduct,
                        submittedProduct.PossibleMetrics,
                        submittedProduct.UnitConversions,
                        dbTransaction);

                    await CreateBatchAndStockAsync(
                        tenantId,
                        selectedExistingProduct,
                        mappedBatch,
                        dbTransaction);

                    continue;
                }

                if (!string.Equals(
                        submittedProduct.Resolution,
                        "NewProduct",
                        StringComparison.OrdinalIgnoreCase))
                {
                    throw new ArgumentException(
                        "Product resolution must be either NewProduct or ExistingProduct.");
                }

                var category = (await _categoryRepository.GetAllAsync(
                        tenantId,
                        dbTransaction))
                    .FirstOrDefault(c =>
                        c.CategoryId == submittedProduct.CategoryId &&
                        c.TenantId == tenantId &&
                        c.IsActive == true);

                if (category == null)
                    throw new InvalidOperationException(
                        $"The selected category for '{submittedProduct.ProductName}' is invalid or inactive.");

                ValidateNewProduct(submittedProduct);
                ValidateSubmittedInvoiceMetric(
                    savedNewProduct.InitialMetric,
                    submittedProduct.InitialMetric);

                var defaultMetric = ParseMetric(
                    submittedProduct.DefaultMetric);

                var possibleMetrics = ParseMetrics(
                    submittedProduct.PossibleMetrics);

                if (!possibleMetrics.Contains(defaultMetric))
                    possibleMetrics.Insert(0, defaultMetric);

                var productId = Guid.NewGuid().ToString("N");

                var product = new Product
                {
                    ProductId = productId,
                    TenantId = tenantId,
                    CategoryId = category.CategoryId,
                    Name = submittedProduct.ProductName.Trim(),
                    DefaultMetric = defaultMetric,
                    PossibleMetrics = possibleMetrics,
                    ReorderQuantity = submittedProduct.ReorderQuantity,
                    ProductSaleTillDate = 0,
                    IsActive = submittedProduct.IsActive
                };

                var productCreated = await _productRepository.CreateAsync(
                    product,
                    dbTransaction);

                if (productCreated <= 0)
                    throw new InvalidOperationException(
                        $"Could not create product '{product.Name}'.");

                var allowedMetrics = new HashSet<MetricEnum>(possibleMetrics);
                var configuredFromMetrics = new HashSet<MetricEnum>();
                var submittedConversions = submittedProduct.UnitConversions ?? [];

                foreach (var conversionDto in submittedConversions)
                {
                    if (!TryParseCanonicalMetric(
                            conversionDto.FromMetric,
                            out var fromMetric))
                    {
                        throw new InvalidOperationException(
                            $"Invalid source metric '{conversionDto.FromMetric}' for '{product.Name}'.");
                    }

                    if (!TryParseCanonicalMetric(
                            conversionDto.ToMetric,
                            out var toMetric))
                    {
                        throw new InvalidOperationException(
                            $"Invalid target metric '{conversionDto.ToMetric}' for '{product.Name}'.");
                    }

                    if (fromMetric == defaultMetric ||
                        toMetric != defaultMetric ||
                        !allowedMetrics.Contains(fromMetric) ||
                        conversionDto.ConversionRate <= 0 ||
                        !configuredFromMetrics.Add(fromMetric))
                    {
                        throw new InvalidOperationException(
                            $"Invalid or duplicate unit conversion for '{product.Name}'. Each additional unit must convert directly to the product's default metric.");
                    }

                    await _unitConversionRepository.CreateAsync(
                        new ProductUnitConversion
                        {
                            TenantId = tenantId,
                            ProductId = productId,
                            FromMetric = fromMetric,
                            ToMetric = toMetric,
                            ConversionRate = conversionDto.ConversionRate
                        },
                        dbTransaction);
                }

                var missingConversions = possibleMetrics
                    .Where(metric => metric != defaultMetric &&
                                     !configuredFromMetrics.Contains(metric))
                    .ToList();

                if (missingConversions.Count > 0)
                {
                    throw new InvalidOperationException(
                        $"A conversion to '{defaultMetric}' is required for every additional unit of '{product.Name}'. Missing: {string.Join(", ", missingConversions)}.");
                }

                var margins = new MarginData
                {
                    TenantId = tenantId,
                    ProductId = productId,
                    MarginAdmin = submittedProduct.Margins.MarginAdmin,
                    MarginSalesman = submittedProduct.Margins.MarginSalesman,
                    MarginDiamondRetailer =
                        submittedProduct.Margins.MarginDiamondRetailer,
                    MarginGoldRetailer =
                        submittedProduct.Margins.MarginGoldRetailer,
                    MarginSilverRetailer =
                        submittedProduct.Margins.MarginSilverRetailer,
                    MarginCustomer = submittedProduct.Margins.MarginCustomer
                };

                await _marginDataRepository.CreateAsync(
                    margins,
                    dbTransaction);

                var categoryUpdated =
                    await _categoryRepository.IncrementProductCountAsync(
                        tenantId,
                        category.CategoryId,
                        dbTransaction);

                if (!categoryUpdated)
                    throw new InvalidOperationException(
                        $"Could not update product count for category '{category.Name}'.");

                var batch = new Batch
                {
                    TenantId = tenantId,
                    ProductId = productId,
                    // dbo.Batches requires these values; use the schema defaults
                    // when optional invoice attributes are not supplied.
                    PurchaseDate = submittedProduct.PurchaseDate ?? DateTime.Now,
                    ExpiryDate = submittedProduct.ExpiryDate,
                    Weight = submittedProduct.Weight ?? 0m,
                    Mrp = submittedProduct.Mrp,
                    CostPrice = submittedProduct.CostPrice
                };

                var createdBatch = await _batchRepository.CreateAsync(
                    batch,
                    dbTransaction);

                var initialMetric = ParseRequiredMetric(
                    submittedProduct.InitialMetric,
                    savedNewProduct.InvoiceLineNumber);
                var newProductConversions = await _unitConversionRepository.GetByProductAsync(
                    tenantId,
                    productId,
                    dbTransaction);
                var convertedInitialQuantity = ProductMetricConversionCalculator.ConvertQuantity(
                    submittedProduct.InitialQuantity,
                    initialMetric,
                    product.DefaultMetric,
                    newProductConversions);

                var stock = new Stock
                {
                    TenantId = tenantId,
                    ProductId = productId,
                    BatchId = createdBatch.BatchId,
                    AvailableQuantity = convertedInitialQuantity
                };

                var stockCreated = await _stocksRepository.CreateAsync(
                    stock,
                    dbTransaction);

                if (stockCreated <= 0)
                    throw new InvalidOperationException(
                        $"Could not create initial stock for '{product.Name}'.");
            }

            cancellationToken.ThrowIfCancellationRequested();

            var confirmed = await _draftRepository.UpdateStatusAsync(
                tenantId,
                importDraftId,
                BillImportDraftStatus.Confirmed,
                DateTime.UtcNow,
                dbTransaction);

            if (!confirmed)
                throw new DBConcurrencyException(
                    "The import was already confirmed, cancelled or expired.");

            await _transaction.CommitTransactionAsync(cancellationToken);

            _logger.LogInformation(
                "Supplier import {ImportId} confirmed for tenant {TenantId}.",
                importDraftId,
                tenantId);

            return true;
        }
        catch
        {
            await RollbackSafelyAsync(importDraftId);
            throw;
        }
    }

    #endregion

    #region Validation Helpers

    private static void ValidateConfirmationRequest(
        ConfirmBillImportRequestDto request)
    {
        if (request.ExistingProducts == null ||
            request.NewProducts == null)
        {
            throw new ArgumentException(
                "Existing and new product collections are required.");
        }

        if (request.ExistingProducts
            .GroupBy(p => p.ItemId)
            .Any(g => g.Count() > 1))
        {
            throw new ArgumentException(
                "Duplicate existing product items were submitted.");
        }

        if (request.NewProducts
            .GroupBy(p => p.ItemId)
            .Any(g => g.Count() > 1))
        {
            throw new ArgumentException(
                "Duplicate new product items were submitted.");
        }

        foreach (var product in request.NewProducts)
        {
            if (!string.Equals(product.Resolution, "NewProduct", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(product.Resolution, "ExistingProduct", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException(
                    "Product resolution must be either NewProduct or ExistingProduct.");
            }
        }

        foreach (var product in request.ExistingProducts)
        {
            if (product.Batches == null)
                throw new ArgumentException(
                    "Batch details are required for existing products.");

            if (product.Batches.GroupBy(b => b.ItemId)
                .Any(g => g.Count() > 1))
            {
                throw new ArgumentException(
                    "Duplicate batch items were submitted.");
            }
        }
    }

    private static void ValidateSubmittedItems(
        BillImportPreviewDto savedPreview,
        ConfirmBillImportRequestDto request)
    {
        var savedExistingIds = savedPreview.ExistingProducts
            .Select(p => p.ItemId)
            .ToHashSet();

        var submittedExistingIds = request.ExistingProducts
            .Select(p => p.ItemId)
            .ToHashSet();

        var savedNewIds = savedPreview.NewProducts
            .Select(p => p.ItemId)
            .ToHashSet();

        var submittedNewIds = request.NewProducts
            .Select(p => p.ItemId)
            .ToHashSet();

        if (!savedExistingIds.SetEquals(submittedExistingIds))
            throw new InvalidOperationException(
                "The existing product list does not match the saved preview.");

        if (!savedNewIds.SetEquals(submittedNewIds))
            throw new InvalidOperationException(
                "The new product list does not match the saved preview.");
    }

    private static void ValidateSubmittedBatches(
        BillImportExistingProductDto savedProduct,
        ConfirmExistingProductImportDto submittedProduct)
    {
        var savedBatchIds = savedProduct.Batches
            .Select(b => b.ItemId)
            .ToHashSet();

        var submittedBatchIds = submittedProduct.Batches
            .Select(b => b.ItemId)
            .ToHashSet();

        if (!savedBatchIds.SetEquals(submittedBatchIds))
            throw new InvalidOperationException(
                $"Batch items for '{savedProduct.ProductName}' do not match the saved preview.");

        foreach (var submittedBatch in submittedProduct.Batches)
        {
            var savedBatch = savedProduct.Batches
                .Single(b => b.ItemId == submittedBatch.ItemId);

            if (savedBatch.ExistingBatchId !=
                submittedBatch.ExistingBatchId)
            {
                throw new InvalidOperationException(
                    "A batch reference was changed after preview generation.");
            }

            ValidateSubmittedInvoiceMetric(
                savedBatch.InvoiceMetric,
                submittedBatch.InvoiceMetric);
        }
    }

    private static void ValidateNewProduct(
        ConfirmNewProductImportDto product)
    {
        if (product.ItemId == Guid.Empty)
            throw new ArgumentException(
                "A valid new product item reference is required.");

        if (string.IsNullOrWhiteSpace(product.ProductName) ||
            product.ProductName.Trim().Length < 2 ||
            product.ProductName.Trim().Length > 200)
        {
            throw new ArgumentException(
                "Product name must contain between 2 and 200 characters.");
        }

        if (product.CategoryId == Guid.Empty)
            throw new ArgumentException(
                $"A category is required for '{product.ProductName}'.");

        if (product.InitialQuantity <= 0)
            throw new ArgumentException(
                $"Initial quantity for '{product.ProductName}' must be greater than zero.");

        if (product.ReorderQuantity < 0 ||
            (product.Weight.HasValue && product.Weight.Value < 0) ||
            product.Mrp <= 0 ||
            product.CostPrice <= 0)
        {
            throw new ArgumentException(
                $"Invalid inventory values for '{product.ProductName}'. Reorder quantity and weight cannot be negative; MRP and cost price must be greater than zero.");
        }

        // Purchase and expiry dates are optional invoice attributes.
        // Do not block import when they are absent or cannot be verified.

        if (product.Margins == null)
            throw new ArgumentException(
                $"Margins are required for '{product.ProductName}'.");

        ValidateMargins(product.Margins);
    }

    private static void ValidateBatchValues(
        decimal quantity,
        DateTime? purchaseDate,
        DateTime? expiryDate,
        decimal? weight,
        decimal mrp,
        decimal costPrice)
    {
        if (quantity <= 0)
            throw new ArgumentException(
                "Invoice quantity must be greater than zero.");

        // Purchase and expiry dates are optional and must not block import.

        if (weight.HasValue && weight.Value < 0)
            throw new ArgumentException(
                "Batch weight cannot be negative.");

        if (mrp <= 0)
            throw new ArgumentException(
                "Batch MRP must be greater than zero.");

        if (costPrice <= 0)
            throw new ArgumentException(
                "Batch cost price must be greater than zero.");
    }

    #endregion

    #region Margin Helpers

    private static BillImportMarginDto MapMargins(MarginData? margins)
    {
        if (margins == null)
            return new BillImportMarginDto();

        return new BillImportMarginDto
        {
            MarginAdmin = margins.MarginAdmin ?? 0m,
            MarginSalesman = margins.MarginSalesman ?? 0m,
            MarginDiamondRetailer = margins.MarginDiamondRetailer ?? 0m,
            MarginGoldRetailer = margins.MarginGoldRetailer ?? 0m,
            MarginSilverRetailer = margins.MarginSilverRetailer ?? 0m,
            MarginCustomer = margins.MarginCustomer ?? 0m
        };
    }

    private static void ValidateMargins(BillImportMarginDto margins)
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

        if (values.Any(value => value < 0 || value > 100))
        {
            throw new ArgumentException(
                "All product margins must be between 0 and 100.");
        }
    }


    #endregion

    #region Batch Helpers

    private async Task ValidateCurrentProductStockAsync(
        Guid tenantId,
        BillImportExistingProductDto savedProduct,
        IDbTransaction transaction)
    {
        if (savedProduct.Batches.Count == 0)
            return;

        var expectedStock = savedProduct.Batches[0].BeforeStockQuantity;

        var currentStocks = await _stocksRepository.GetByProductAsync(
            tenantId,
            savedProduct.ProductId,
            transaction);

        var currentStock = currentStocks
            .Where(s =>
                s.TenantId == tenantId &&
                s.ProductId == savedProduct.ProductId)
            .Sum(s => s.AvailableQuantity);

        if (currentStock != expectedStock)
        {
            throw new DBConcurrencyException(
                $"Stock for '{savedProduct.ProductName}' changed after " +
                "the preview was generated. Generate a fresh preview before importing.");
        }
    }

    /// <summary>
    /// Persists only explicit admin-approved conversion rules for an existing
    /// tenant product. Existing rules are never silently overwritten.
    /// </summary>
    private async Task ApplyAdminApprovedConversionsAsync(
        Guid tenantId,
        Product product,
        IEnumerable<string>? submittedPossibleMetrics,
        IEnumerable<ProductUnitConversionDto>? submittedConversions,
        IDbTransaction transaction)
    {
        if (product.TenantId != tenantId)
        {
            throw new InvalidOperationException(
                "The selected product does not belong to the current tenant.");
        }

        var requestedConversions = (submittedConversions ?? []).ToList();
        var existingConversions = (await _unitConversionRepository.GetByProductAsync(
                tenantId,
                product.ProductId,
                transaction))
            .ToList();

        // The request contains the complete admin-approved metric list.
        // Preserve the saved list when older clients omit it, and never allow
        // supplier onboarding to silently remove an existing supported metric.
        var requestedMetricNames = (submittedPossibleMetrics ?? [])
            .Where(metric => !string.IsNullOrWhiteSpace(metric))
            .Select(metric => metric.Trim())
            .ToList();

        var allowedMetrics = new HashSet<MetricEnum>(product.PossibleMetrics)
        {
            product.DefaultMetric
        };

        if (requestedMetricNames.Count > 0)
        {
            var submittedMetrics = new HashSet<MetricEnum>();

            foreach (var metricName in requestedMetricNames)
            {
                if (!TryParseCanonicalMetric(metricName, out var metric))
                {
                    throw new InvalidOperationException(
                        $"Unsupported metric '{metricName}' submitted for '{product.Name}'.");
                }

                if (!submittedMetrics.Add(metric))
                {
                    throw new InvalidOperationException(
                        $"Duplicate metric '{metricName}' submitted for '{product.Name}'.");
                }
            }

            if (!submittedMetrics.Contains(product.DefaultMetric))
            {
                throw new InvalidOperationException(
                    $"The default inventory metric '{product.DefaultMetric}' must remain supported for '{product.Name}'.");
            }

            if (!allowedMetrics.IsSubsetOf(submittedMetrics))
            {
                throw new InvalidOperationException(
                    $"Existing supported metrics cannot be removed during supplier bill import for '{product.Name}'.");
            }

            if (!allowedMetrics.SetEquals(submittedMetrics))
            {
                product.PossibleMetrics = submittedMetrics
                    .Where(metric => metric != product.DefaultMetric)
                    .OrderBy(metric => metric.ToString(), StringComparer.Ordinal)
                    .ToList();

                if (!await _productRepository.UpdateAsync(product, transaction))
                {
                    throw new DBConcurrencyException(
                        $"Could not update supported metrics for '{product.Name}'. The product may have changed. Generate a fresh preview and try again.");
                }
            }

            allowedMetrics = submittedMetrics;
        }

        var requestedPairs = new HashSet<(MetricEnum From, MetricEnum To)>();
        var conversionsToCreate = new List<ProductUnitConversion>();
        var combinedConversions = existingConversions.ToList();

        foreach (var conversionDto in requestedConversions)
        {
            if (conversionDto == null)
            {
                throw new InvalidOperationException(
                    $"A conversion rule for '{product.Name}' is empty.");
            }

            if (!TryParseCanonicalMetric(conversionDto.FromMetric, out var fromMetric))
            {
                throw new InvalidOperationException(
                    $"Invalid source metric '{conversionDto.FromMetric}' for '{product.Name}'.");
            }

            if (!TryParseCanonicalMetric(conversionDto.ToMetric, out var toMetric))
            {
                throw new InvalidOperationException(
                    $"Invalid target metric '{conversionDto.ToMetric}' for '{product.Name}'.");
            }

            if (fromMetric == toMetric ||
                !allowedMetrics.Contains(fromMetric) ||
                !allowedMetrics.Contains(toMetric))
            {
                throw new InvalidOperationException(
                    $"The conversion for '{product.Name}' must connect two different metrics configured for that product.");
            }

            if (conversionDto.ConversionRate <= 0)
            {
                throw new InvalidOperationException(
                    $"The conversion rate for '{product.Name}' must be greater than zero.");
            }

            if (!requestedPairs.Add((fromMetric, toMetric)))
            {
                throw new InvalidOperationException(
                    $"More than one conversion was submitted for '{fromMetric}' to '{toMetric}' on '{product.Name}'.");
            }

            var existingDirect = existingConversions.FirstOrDefault(c =>
                c.FromMetric == fromMetric && c.ToMetric == toMetric);

            if (existingDirect != null)
            {
                if (existingDirect.ConversionRate != conversionDto.ConversionRate)
                {
                    throw new InvalidOperationException(
                        $"A different conversion rate for '{fromMetric}' to '{toMetric}' already exists for '{product.Name}'. Existing rules are not overwritten automatically.");
                }

                continue;
            }

            var proposed = new ProductUnitConversion
            {
                TenantId = tenantId,
                ProductId = product.ProductId,
                FromMetric = fromMetric,
                ToMetric = toMetric,
                ConversionRate = conversionDto.ConversionRate
            };

            combinedConversions.Add(proposed);
            conversionsToCreate.Add(proposed);
        }

        // Validate the complete product-specific graph before writing any new rule.
        // The shared calculator checks reverse and indirect paths as well as
        // contradictory relationships; no other product's rules are consulted.
        foreach (var conversion in combinedConversions)
        {
            _ = ProductMetricConversionCalculator.GetRateBetweenMetrics(
                conversion.FromMetric,
                conversion.ToMetric,
                combinedConversions);
        }

        foreach (var conversion in conversionsToCreate)
        {
            var createdId = await _unitConversionRepository.CreateAsync(
                conversion,
                transaction);

            if (createdId == Guid.Empty)
            {
                throw new InvalidOperationException(
                    $"Could not save the approved conversion for '{product.Name}'.");
            }
        }
    }

    private async Task CreateBatchAndStockAsync(
        Guid tenantId,
        Product product,
        ConfirmBatchImportDto request,
        IDbTransaction transaction)
    {
        ValidateBatchValues(
            request.InvoiceQuantity,
            request.PurchaseDate,
            request.ExpiryDate,
            request.Weight,
            request.Mrp,
            request.CostPrice);

        var invoiceMetric = ParseRequiredMetric(
            request.InvoiceMetric,
            0);
        var conversions = await _unitConversionRepository.GetByProductAsync(
            tenantId,
            product.ProductId,
            transaction);
        var stockQuantity = ProductMetricConversionCalculator.ConvertQuantity(
            request.InvoiceQuantity,
            invoiceMetric,
            product.DefaultMetric,
            conversions);

        var batch = new Batch
        {
            TenantId = tenantId,
            ProductId = product.ProductId,
            // dbo.Batches requires these values; use the schema defaults
            // when optional invoice attributes are not supplied.
            PurchaseDate = request.PurchaseDate ?? DateTime.Now,
            ExpiryDate = request.ExpiryDate,
            Weight = request.Weight ?? 0m,
            Mrp = request.Mrp,
            CostPrice = request.CostPrice
        };

        var createdBatch = await _batchRepository.CreateAsync(
            batch,
            transaction);

        if (createdBatch == null || createdBatch.BatchId == Guid.Empty)
        {
            throw new InvalidOperationException(
                "Supplier batch could not be created.");
        }

        var stock = new Stock
        {
            TenantId = tenantId,
            ProductId = product.ProductId,
            BatchId = createdBatch.BatchId,
            AvailableQuantity = stockQuantity
        };

        var stockCreated = await _stocksRepository.CreateAsync(
            stock,
            transaction);

        if (stockCreated <= 0)
        {
            throw new InvalidOperationException(
                "Stock record could not be created for the supplier batch.");
        }
    }

    private static MetricEnum ParseRequiredMetric(string? unit, int invoiceLineNumber)
    {
        if (TryParseCanonicalMetric(unit, out var metric))
            return metric;

        throw new InvalidOperationException(
            $"Invoice line {invoiceLineNumber}: unit '{unit}' is missing or unsupported. " +
            $"Select one of the supported inventory metrics: {GetSupportedMetricNames()}. " +
            "No unit conversion was assumed.");
    }

    private static bool TryParseCanonicalMetric(
        string? value,
        out MetricEnum metric)
    {
        metric = default;

        if (string.IsNullOrWhiteSpace(value))
            return false;

        // Match enum names only. Enum.TryParse also accepts numeric strings,
        // which are not valid API/UI metric values even when their number exists.
        var normalizedValue = value.Trim();
        foreach (var metricName in Enum.GetNames<MetricEnum>())
        {
            if (string.Equals(
                    metricName,
                    normalizedValue,
                    StringComparison.OrdinalIgnoreCase))
            {
                metric = Enum.Parse<MetricEnum>(metricName);
                return true;
            }
        }

        return false;
    }

    private static string GetSupportedMetricNames()
    {
        return string.Join(", ", Enum.GetNames<MetricEnum>());
    }

    private static void ValidateSubmittedInvoiceMetric(
        string? savedMetric,
        string? submittedMetric)
    {
        if (string.IsNullOrWhiteSpace(savedMetric) ||
            string.IsNullOrWhiteSpace(submittedMetric) ||
            !string.Equals(savedMetric.Trim(), submittedMetric.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "The invoice unit does not match the saved preview. Generate a fresh preview before confirming the import.");
        }
    }

    private static decimal GetRateToDefaultMetric(
        MetricEnum defaultMetric,
        MetricEnum fromMetric,
        IEnumerable<ProductUnitConversion> conversions)
    {
        return ProductMetricConversionCalculator.GetRateToDefaultMetric(
            defaultMetric,
            fromMetric,
            conversions);
    }

    #endregion

    #region Preview Helpers

    private static List<BillImportValidationMessageDto> ValidateExtractedInvoiceLine(
        BillDocumentExtractionLineDto line,
        int index)
    {
        var messages = new List<BillImportValidationMessageDto>();
        var lineNumber = line.LineNumber > 0 ? line.LineNumber : index + 1;

        void Add(string code, string severity, string field, string message)
        {
            messages.Add(new BillImportValidationMessageDto
            {
                Code = code,
                Severity = severity,
                Field = field,
                Message = $"Invoice line {lineNumber}: {message}"
            });
        }

        // Critical inventory identity and stock quantity checks.
        if (string.IsNullOrWhiteSpace(line.ProductName))
        {
            Add(
                "PRODUCT_NAME_REQUIRED",
                "Error",
                "ProductName",
                "Product name is missing. Admin review is required.");
        }

        if (line.Quantity <= 0)
        {
            Add(
                "INVALID_QUANTITY",
                "Error",
                "Quantity",
                "Received quantity must be greater than zero.");
        }

        // Financial values are important for a usable inventory batch.
        // Keep these as preview warnings so the admin can complete them
        // before confirmation; final confirmation validates them strictly.
        if (!line.Mrp.HasValue || line.Mrp.Value <= 0)
        {
            Add(
                "MRP_MISSING_OR_INVALID",
                "Warning",
                "Mrp",
                "MRP is missing or invalid. Enter a value greater than zero before confirmation.");
        }

        if (!line.CostPrice.HasValue || line.CostPrice.Value <= 0)
        {
            Add(
                "COST_PRICE_MISSING_OR_INVALID",
                "Warning",
                "CostPrice",
                "Purchase cost is missing or invalid. Enter a value greater than zero before confirmation.");
        }

        // Purchase date, expiry date, category, weight and packaging details
        // are optional descriptive attributes. Their absence or uncertainty
        // must not create validation messages or block preview generation.

        return messages;
    }

    private static void AddNewProductPreview(
        BillImportPreviewDto preview,
        BillDocumentExtractionLineDto line,
        BillProductMatchResultDto? match,
        int index,
        IReadOnlyDictionary<string, Product> candidateLookup,
        IReadOnlyCollection<Category> tenantCategories)
    {
        var metric = ParseRequiredMetric(
            line.Unit,
            line.LineNumber > 0 ? line.LineNumber : index + 1);

        var newProduct = new BillImportNewProductDto
        {
            ItemId = Guid.NewGuid(),
            InvoiceLineNumber = line.LineNumber > 0 ? line.LineNumber : index + 1,
            ExtractedProductName = line.ProductName ?? string.Empty,
            ProductName = line.ProductName,
            MatchStatus = match?.MatchStatus ?? "NeedsReview",
            MatchConfidence = match?.Confidence ?? 0m,
            MatchReason = match?.MatchReason,
            DefaultMetric = metric.ToString(),
            PossibleMetrics = [metric.ToString()],
            ReorderQuantity = 0,
            InitialQuantity = line.Quantity,
            InitialMetric = metric.ToString(),
            InitialConversionRateToDefaultMetric = 1m,
            ConvertedInitialQuantity = line.Quantity,
            InitialConversionStatus = "NotRequired",
            PurchaseDate = line.PurchaseDate,
            ExpiryDate = line.ExpiryDate,
            Weight = line.Weight,
            WeightUnit = line.WeightUnit,
            CategoryName = line.CategoryName,
            CategoryConfidence = line.CategoryConfidence,
            CategoryEvidence = line.CategoryEvidence,
            CategoryId = ResolveExactTenantCategoryId(
                line.CategoryName,
                tenantCategories),
            Mrp = line.Mrp,
            CostPrice = line.CostPrice ?? 0,
            SuggestedCandidateKey = match?.SuggestedCandidateKey,
            SuggestedProductId =
                match?.SuggestedCandidateKey != null &&
                candidateLookup.TryGetValue(
                    match.SuggestedCandidateKey,
                    out var suggestedProduct)
                    ? suggestedProduct.ProductId
                    : null,
            MatchAlternatives = MapMatchAlternatives(match, candidateLookup)
        };

        newProduct.ValidationMessages.AddRange(
            ValidateExtractedInvoiceLine(line, index));

        preview.NewProducts.Add(newProduct);
    }

    private static Guid? ResolveExactTenantCategoryId(
        string? extractedCategoryName,
        IReadOnlyCollection<Category> tenantCategories)
    {
        if (string.IsNullOrWhiteSpace(extractedCategoryName))
            return null;

        var normalizedName = extractedCategoryName.Trim();

        var exactMatches = tenantCategories
            .Where(category =>
                string.Equals(
                    category.Name?.Trim(),
                    normalizedName,
                    StringComparison.OrdinalIgnoreCase))
            .Take(2)
            .ToList();

        // Only auto-select an unambiguous exact tenant-category match.
        // Fuzzy or uncertain category suggestions remain for admin review.
        return exactMatches.Count == 1
            ? exactMatches[0].CategoryId
            : null;
    }

    private static List<BillImportProductMatchAlternativeDto> MapMatchAlternatives(
        BillProductMatchResultDto? match,
        IReadOnlyDictionary<string, Product> candidateLookup)
    {
        if (match?.Alternatives == null)
            return [];

        return match.Alternatives
            .Where(alternative =>
                !string.IsNullOrWhiteSpace(alternative.CandidateKey) &&
                candidateLookup.ContainsKey(alternative.CandidateKey))
            .Select(alternative =>
            {
                var product = candidateLookup[alternative.CandidateKey];
                return new BillImportProductMatchAlternativeDto
                {
                    CandidateKey = alternative.CandidateKey,
                    ProductId = product.ProductId,
                    ProductName = product.Name,
                    DefaultMetric = product.DefaultMetric.ToString(),
                    PossibleMetrics = product.PossibleMetrics
                        .Select(metric => metric.ToString())
                        .Distinct(StringComparer.Ordinal)
                        .ToList(),
                    Confidence = alternative.Confidence,
                    Reason = alternative.Reason
                };
            })
            .ToList();
    }

    private static IEnumerable<BillImportValidationMessageDto> GetAllValidationMessages(
        BillImportPreviewDto preview)
    {
        return preview.ValidationMessages
            .Concat(preview.ExistingProducts.SelectMany(p => p.ValidationMessages))
            .Concat(preview.ExistingProducts
                .SelectMany(p => p.Batches)
                .SelectMany(b => b.ValidationMessages))
            .Concat(preview.NewProducts.SelectMany(p => p.ValidationMessages));
    }

    private static MetricEnum ParseMetric(string? unit)
    {
        if (TryParseCanonicalMetric(unit, out var metric))
            return metric;

        throw new ArgumentException(
            $"Product metric '{unit}' is missing or unsupported. " +
            $"Supported metrics: {GetSupportedMetricNames()}.",
            nameof(unit));
    }

    private static List<MetricEnum> ParseMetrics(
        IEnumerable<string>? values)
    {
        if (values == null)
            return [];

        var metrics = new List<MetricEnum>();
        foreach (var value in values)
        {
            if (string.IsNullOrWhiteSpace(value))
                continue;

            if (!TryParseCanonicalMetric(value, out var metric))
            {
                throw new ArgumentException(
                    $"Invalid product metric: '{value}'. " +
                    $"Supported metrics: {GetSupportedMetricNames()}.");
            }

            if (!metrics.Contains(metric))
                metrics.Add(metric);
        }

        return metrics;
    }

    private static int CountMessages(
        BillImportPreviewDto preview,
        string severity)
    {
        return preview.ValidationMessages.Count(m =>
                   string.Equals(
                       m.Severity,
                       severity,
                       StringComparison.OrdinalIgnoreCase))
               +
               preview.ExistingProducts
                   .SelectMany(p => p.ValidationMessages)
                   .Count(m => string.Equals(
                       m.Severity,
                       severity,
                       StringComparison.OrdinalIgnoreCase))
               +
               preview.ExistingProducts
                   .SelectMany(p => p.Batches)
                   .SelectMany(b => b.ValidationMessages)
                   .Count(m => string.Equals(
                       m.Severity,
                       severity,
                       StringComparison.OrdinalIgnoreCase))
               +
               preview.NewProducts
                   .SelectMany(p => p.ValidationMessages)
                   .Count(m => string.Equals(
                       m.Severity,
                       severity,
                       StringComparison.OrdinalIgnoreCase));
    }

    #endregion

    #region Transaction Helpers

    private IDbTransaction GetCurrentTransaction()
    {
        return _transaction.CurrentTransaction
            ?? throw new InvalidOperationException(
                "No active database transaction is available.");
    }

    private async Task RollbackSafelyAsync(Guid importDraftId)
    {
        if (_transaction.CurrentTransaction == null)
            return;

        try
        {
            await _transaction.RollbackTransactionAsync();
        }
        catch (Exception rollbackException)
        {
            _logger.LogError(
                rollbackException,
                "Rollback failed for supplier import {ImportId}.",
                importDraftId);
        }
    }

    #endregion
}
