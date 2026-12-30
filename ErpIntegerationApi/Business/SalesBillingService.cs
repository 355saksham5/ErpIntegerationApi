using System.Data;
using System.Text.Json;
using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;
using ErpIntegerationApi.Models.Internal;
using ErpIntegerationApi.Repository;

namespace ErpIntegerationApi.Business;

internal sealed class SalesBillingService : ISalesBillingService
{
    private const string BillNumberPrefix = "BILL-";

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly ITenantContext _tenantContext;
    private readonly ITransaction _transaction;
    private readonly IBillingLogRepository _billingLogRepository;
    private readonly ITenantBillSequenceRepository _sequenceRepository;
    private readonly ITenantRepository _tenantRepository;
    private readonly IProductRepository _productRepository;
    private readonly IBatchRepository _batchRepository;
    private readonly IStocksRepository _stocksRepository;
    private readonly IMarginDataRepository _marginDataRepository;
    private readonly IProductUnitConversionRepository _productUnitConversionRepository;

    public SalesBillingService(
        ITenantContext tenantContext,
        ITransaction transaction,
        IBillingLogRepository billingLogRepository,
        ITenantBillSequenceRepository sequenceRepository,
        ITenantRepository tenantRepository,
        IProductRepository productRepository,
        IBatchRepository batchRepository,
        IStocksRepository stocksRepository,
        IMarginDataRepository marginDataRepository,
        IProductUnitConversionRepository productUnitConversionRepository)
    {
        _tenantContext = tenantContext;
        _transaction = transaction;
        _billingLogRepository = billingLogRepository;
        _sequenceRepository = sequenceRepository;
        _tenantRepository = tenantRepository;
        _productRepository = productRepository;
        _batchRepository = batchRepository;
        _stocksRepository = stocksRepository;
        _marginDataRepository = marginDataRepository;
        _productUnitConversionRepository = productUnitConversionRepository;
    }

    public async Task<SalesBillResponseDto> CreateBillAsync(
        CreateSalesBillRequestDto request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        var tenantId = _tenantContext.TenantId;

        if (tenantId == Guid.Empty)
            throw new UnauthorizedAccessException("Invalid tenant context.");

        if (request.RequestId == Guid.Empty)
            throw new ArgumentException("Request ID is required.");

        if (string.IsNullOrWhiteSpace(request.CustomerName))
            throw new ArgumentException("Customer name is required.");

        var customerName = request.CustomerName.Trim();

        if (customerName.Length > 150)
            throw new ArgumentException("Customer name cannot exceed 150 characters.");

        if (!Enum.IsDefined(request.CustomerType))
            throw new ArgumentException("Invalid customer type.");

        if (request.Items is null || request.Items.Count == 0)
            throw new ArgumentException("At least one product is required.");

        // A retry with the same request ID must return the original bill.
        var existingBill = await _billingLogRepository.GetByRequestIdAsync(
            tenantId,
            request.RequestId);

        if (existingBill is not null)
            return DeserializeBill(existingBill);

        var tenant = await _tenantRepository.GetByIdAsync(tenantId);

        if (tenant is null || !tenant.IsActive)
            throw new InvalidOperationException("The tenant is unavailable.");

        var requestedItems = ConsolidateItems(request.Items);

        await _transaction.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        try
        {
            IDbTransaction dbTransaction = _transaction.CurrentTransaction
                ?? throw new InvalidOperationException(
                    "The billing transaction could not be started.");

            // Check again inside the transaction to reduce duplicate processing
            // when the same request is submitted concurrently.
            existingBill = await _billingLogRepository.GetByRequestIdAsync(
                tenantId,
                request.RequestId,
                dbTransaction);

            if (existingBill is not null)
            {
                await _transaction.RollbackTransactionAsync();
                return DeserializeBill(existingBill);
            }

            var allocationsByProduct =
                new Dictionary<string, SalesBillBatchAllocationResult>(
                    StringComparer.OrdinalIgnoreCase);

            var responseItems = new List<SalesBillItemResponseDto>();

            var rowNumber = 1;

            foreach (var requestedItem in requestedItems)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var product = await _productRepository.GetByIdAsync(
                    tenantId,
                    requestedItem.ProductId,
                    dbTransaction);

                if (product is null || !product.IsActive)
                    throw new InvalidOperationException(
                        $"Product '{requestedItem.ProductId}' was not found or is inactive.");

                if (!Enum.IsDefined(requestedItem.Unit))
                    throw new InvalidOperationException(
                        $"Invalid unit for product '{product.Name}'.");

                if (product.PossibleMetrics is null ||
                    !product.PossibleMetrics.Contains(requestedItem.Unit))
                {
                    throw new InvalidOperationException(
                        $"Unit '{requestedItem.Unit}' is not configured for '{product.Name}'.");
                }

                var conversions = await _productUnitConversionRepository.GetByProductAsync(
                    tenantId,
                    product.ProductId,
                    dbTransaction);

                var conversionRate = ProductMetricConversionCalculator.GetRateToDefaultMetric(
                    product.DefaultMetric,
                    requestedItem.Unit,
                    conversions);

                // Stock is always stored in the product's default metric.
                // Convert the selected sales quantity before FIFO allocation.
                var baseQuantity = checked(requestedItem.Quantity * conversionRate);

                var allocation = await AllocateAndLockStockAsync(
                    tenantId,
                    product.ProductId,
                    baseQuantity,
                    dbTransaction,
                    cancellationToken);

                allocationsByProduct.Add(product.ProductId, allocation);

                var margins = await _marginDataRepository.GetByProductAsync(
                    tenantId,
                    product.ProductId,
                    dbTransaction);

                if (margins is null)
                    throw new InvalidOperationException(
                        $"Margin configuration is missing for '{product.Name}'.");

                // Pricing uses the selected customer's type and the highest
                // cost price among the batches allocated to this product.
                var pricing = SalesBillPricingCalculator.Calculate(
                    allocation.Allocations.Select(x => x.CostPrice),
                    margins,
                    request.CustomerType);

                var marginPercent = requestedItem.MarginPercent
                    ?? pricing.MarginPercent;

                if (marginPercent < 0 || marginPercent > 100)
                    throw new InvalidOperationException(
                        $"Margin for '{product.Name}' must be between 0 and 100.");

                // Pricing calculator returns CP per default metric. Convert it
                // to the selected sales metric before applying the margin.
                var selectedUnitCostPrice = checked(
                    pricing.CostPrice * conversionRate);

                var sellingPrice = decimal.Round(
                    selectedUnitCostPrice * (1 + marginPercent / 100m),
                    2,
                    MidpointRounding.AwayFromZero);

                var total = decimal.Round(
                    sellingPrice * requestedItem.Quantity,
                    2,
                    MidpointRounding.AwayFromZero);

                responseItems.Add(new SalesBillItemResponseDto
                {
                    RowNumber = rowNumber++,
                    ProductId = product.ProductId,
                    ProductName = product.Name,
                    Quantity = requestedItem.Quantity,
                    Unit = requestedItem.Unit,
                    CostPrice = selectedUnitCostPrice,
                    MarginPercent = marginPercent,
                    SellingPrice = sellingPrice,
                    Total = total,
                    BatchAllocations = allocation.Allocations
                        .Select(x => new SalesBillBatchAllocationResponseDto
                        {
                            BatchId = x.BatchId,
                            PurchaseDate = x.PurchaseDate,
                            Quantity = x.Quantity,
                            CostPrice = x.CostPrice
                        })
                        .ToList()
                });
            }

            // Deduct stock only after all requested products have been
            // successfully validated and allocated.
            foreach (var allocation in allocationsByProduct.Values)
            {
                await DeductAllocatedStockAsync(
                    tenantId,
                    allocation,
                    dbTransaction);
            }

            var sequence = await _sequenceRepository.AllocateNextAsync(
                tenantId,
                dbTransaction);

            var billSerialNumber = $"{BillNumberPrefix}{sequence:D6}";

            var response = new SalesBillResponseDto
            {
                BillSerialNumber = billSerialNumber,
                TenantName = tenant.Name,
                CustomerName = customerName,
                CustomerType = request.CustomerType.ToString(),
                BillDate = request.BillDate,
                Items = responseItems,
                GrandTotal = decimal.Round(
                    responseItems.Sum(x => x.Total),
                    2,
                    MidpointRounding.AwayFromZero),
                CreatedAt = DateTime.UtcNow
            };

            var persistedBill = new PersistedSalesBill
            {
                Bill = response,
                BatchAllocations = allocationsByProduct
                    .SelectMany(pair => pair.Value.Allocations.Select(
                        allocation => new PersistedBatchAllocation
                        {
                            ProductId = pair.Key,
                            BatchId = allocation.BatchId,
                            PurchaseDate = allocation.PurchaseDate,
                            Quantity = allocation.Quantity,
                            CostPrice = allocation.CostPrice
                        }))
                    .ToList()
            };

            var billingLog = new BillingLogs
            {
                TenantId = tenantId,
                BillId = billSerialNumber,

                // Independently entered customers are not tenant users.
                TenantUserId = null,

                RequestId = request.RequestId,

                // Customer name and type are persisted within BillData.
                BillData = JsonSerializer.Serialize(
                    persistedBill,
                    JsonOptions)
            };

            var createdLog = await _billingLogRepository.CreateAsync(
                billingLog,
                dbTransaction);

            response.BillingLogId = createdLog.BillingLogId;
            response.CreatedAt = createdLog.CreatedAt;

            // Store the generated database values in the JSON record too.
            persistedBill.Bill.BillingLogId = createdLog.BillingLogId;
            persistedBill.Bill.CreatedAt = createdLog.CreatedAt;

            var updated = await _billingLogRepository.UpdateBillDataAsync(
                tenantId,
                createdLog.BillingLogId,
                JsonSerializer.Serialize(persistedBill, JsonOptions),
                dbTransaction);

            if (!updated)
                throw new InvalidOperationException(
                    "The saved bill details could not be updated.");

            await _transaction.CommitTransactionAsync(cancellationToken);

            return response;
        }
        catch
        {
            await _transaction.RollbackTransactionAsync();
            throw;
        }
    }

    public async Task<SalesBillResponseDto?> GetBillByIdAsync(
        Guid billingLogId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (billingLogId == Guid.Empty)
            throw new ArgumentException("Bill ID is required.");

        var billingLog = await _billingLogRepository.GetByIdAsync(
            _tenantContext.TenantId,
            billingLogId);

        return billingLog is null
            ? null
            : DeserializeBill(billingLog);
    }

    private async Task<SalesBillBatchAllocationResult> AllocateAndLockStockAsync(
        Guid tenantId,
        string productId,
        decimal requestedQuantity,
        IDbTransaction transaction,
        CancellationToken cancellationToken)
    {
        if (requestedQuantity <= 0)
            throw new InvalidOperationException(
                $"Quantity for product '{productId}' must be greater than zero.");

        var batches = (await _batchRepository.GetByProductAsync(
                tenantId,
                productId,
                transaction))
            .Where(batch => batch.CostPrice >= 0)
            // FEFO: batches with an expiry date are consumed first,
            // ordered by the earliest expiry. Batches without an expiry
            // date fall back to oldest-received-first (PurchaseDate).
            .OrderBy(batch => batch.ExpiryDate.HasValue ? 0 : 1)
            .ThenBy(batch => batch.ExpiryDate ?? batch.PurchaseDate)
            .ThenBy(batch => batch.PurchaseDate)
            .ThenBy(batch => batch.BatchId)
            .ToList();

        var allocations = new List<SalesBillBatchAllocation>();
        var remainingQuantity = requestedQuantity;

        foreach (var batch in batches)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (remainingQuantity <= 0)
                break;

            var stock = await _stocksRepository.GetForUpdateAsync(
                tenantId,
                productId,
                batch.BatchId,
                transaction);

            if (stock is null || stock.AvailableQuantity <= 0)
                continue;

            var quantityToTake = Math.Min(
                remainingQuantity,
                stock.AvailableQuantity);

            allocations.Add(new SalesBillBatchAllocation
            {
                BatchId = batch.BatchId,
                PurchaseDate = batch.PurchaseDate,
                CostPrice = batch.CostPrice,
                AvailableQuantity = stock.AvailableQuantity,
                Quantity = quantityToTake,
                StockRowVersion = stock.RowVersion
            });

            remainingQuantity -= quantityToTake;
        }

        if (remainingQuantity > 0)
        {
            var availableQuantity = requestedQuantity - remainingQuantity;

            throw new InvalidOperationException(
                $"Insufficient stock for '{productId}'. " +
                $"Requested: {requestedQuantity}, Available: {availableQuantity}.");
        }

        return new SalesBillBatchAllocationResult
        {
            ProductId = productId,
            RequestedQuantity = requestedQuantity,
            Allocations = allocations,
            HighestCostPrice = allocations.Max(x => x.CostPrice)
        };
    }

    private async Task DeductAllocatedStockAsync(
        Guid tenantId,
        SalesBillBatchAllocationResult allocation,
        IDbTransaction transaction)
    {
        foreach (var item in allocation.Allocations)
        {
            var deducted = await _stocksRepository.DeductQuantityAsync(
                tenantId,
                allocation.ProductId,
                item.BatchId,
                item.Quantity,
                item.StockRowVersion,
                transaction);

            if (!deducted)
                throw new InvalidOperationException(
                    $"Stock deduction failed for batch '{item.BatchId}'. Please retry.");

            var updatedStock = await _stocksRepository.GetForUpdateAsync(
                tenantId,
                allocation.ProductId,
                item.BatchId,
                transaction);

            if (updatedStock is not null &&
                updatedStock.AvailableQuantity == 0)
            {
                await _stocksRepository.DeleteIfZeroAsync(
                    tenantId,
                    allocation.ProductId,
                    item.BatchId,
                    transaction);
            }
        }
    }

    private static List<ConsolidatedSalesItem> ConsolidateItems(
        IReadOnlyCollection<CreateSalesBillItemRequestDto> items)
    {
        var grouped = new Dictionary<string, ConsolidatedSalesItem>(
            StringComparer.OrdinalIgnoreCase);

        foreach (var item in items)
        {
            if (string.IsNullOrWhiteSpace(item.ProductId))
                throw new ArgumentException(
                    "Every bill line must have a product.");

            if (item.Quantity <= 0)
                throw new ArgumentException(
                    $"Quantity must be greater than zero for '{item.ProductId}'.");

            if (grouped.TryGetValue(item.ProductId, out var existing))
            {
                if (existing.Unit != item.Unit)
                    throw new ArgumentException(
                        $"Product '{item.ProductId}' has multiple units in the same bill.");

                if (existing.MarginPercent.HasValue &&
                    item.MarginPercent.HasValue &&
                    existing.MarginPercent.Value != item.MarginPercent.Value)
                {
                    throw new ArgumentException(
                        $"Product '{item.ProductId}' has conflicting margin overrides.");
                }

                existing.Quantity += item.Quantity;
                existing.MarginPercent ??= item.MarginPercent;
            }
            else
            {
                grouped.Add(item.ProductId, new ConsolidatedSalesItem
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    Unit = item.Unit,
                    MarginPercent = item.MarginPercent
                });
            }
        }

        return grouped.Values.ToList();
    }

    private static SalesBillResponseDto DeserializeBill(
        BillingLogs billingLog)
    {
        try
        {
            var persisted = JsonSerializer.Deserialize<PersistedSalesBill>(
                billingLog.BillData,
                JsonOptions);

            if (persisted?.Bill is not null)
                return persisted.Bill;

            // Backward compatibility for older records that stored
            // the response DTO directly in BillData.
            var legacy = JsonSerializer.Deserialize<SalesBillResponseDto>(
                billingLog.BillData,
                JsonOptions);

            return legacy ?? throw new InvalidOperationException();
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                $"Saved bill '{billingLog.BillId}' could not be read.",
                exception);
        }
    }

    private sealed class ConsolidatedSalesItem
    {
        public string ProductId { get; init; } = string.Empty;
        public decimal Quantity { get; set; }
        public MetricEnum Unit { get; init; }
        public decimal? MarginPercent { get; set; }
    }

    private sealed class PersistedSalesBill
    {
        public SalesBillResponseDto Bill { get; set; } = new();

        public List<PersistedBatchAllocation> BatchAllocations { get; set; } = [];
    }

    private sealed class PersistedBatchAllocation
    {
        public string ProductId { get; set; } = string.Empty;
        public Guid BatchId { get; set; }
        public DateTime PurchaseDate { get; set; }
        public decimal Quantity { get; set; }
        public decimal CostPrice { get; set; }
    }
}
