using ErpIntegerationApi.Models.External;

namespace ErpIntegerationApi.Business;

internal static class SalesBillBatchAllocator
{
    public static SalesBillBatchAllocationResult Allocate(
        IEnumerable<Batch> batches,
        IEnumerable<Stock> stocks,
        string productId,
        decimal requestedQuantity)
    {
        ArgumentNullException.ThrowIfNull(batches);
        ArgumentNullException.ThrowIfNull(stocks);

        if (string.IsNullOrWhiteSpace(productId))
            throw new ArgumentException(
                "Product ID is required.",
                nameof(productId));

        if (requestedQuantity <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(requestedQuantity),
                "Requested quantity must be greater than zero.");

        var batchLookup = batches
            .Where(batch =>
                batch.ProductId == productId &&
                batch.CostPrice >= 0)
            .ToDictionary(batch => batch.BatchId);

        var availableBatches = stocks
            .Where(stock =>
                stock.ProductId == productId &&
                stock.AvailableQuantity > 0 &&
                batchLookup.ContainsKey(stock.BatchId))
            .Select(stock => new
            {
                Batch = batchLookup[stock.BatchId],
                Stock = stock
            })
            .OrderBy(item => item.Batch.PurchaseDate)
            .ThenBy(item => item.Batch.BatchId)
            .ToList();

        var remainingQuantity = requestedQuantity;
        var allocations = new List<SalesBillBatchAllocation>();

        foreach (var item in availableBatches)
        {
            if (remainingQuantity <= 0)
                break;

            var quantityToTake = Math.Min(
                remainingQuantity,
                item.Stock.AvailableQuantity);

            allocations.Add(new SalesBillBatchAllocation
            {
                BatchId = item.Batch.BatchId,
                PurchaseDate = item.Batch.PurchaseDate,
                CostPrice = item.Batch.CostPrice,
                AvailableQuantity = item.Stock.AvailableQuantity,
                Quantity = quantityToTake,
                StockRowVersion = item.Stock.RowVersion
            });

            remainingQuantity -= quantityToTake;
        }

        if (remainingQuantity > 0)
        {
            var availableQuantity = requestedQuantity - remainingQuantity;

            throw new InvalidOperationException(
                $"Insufficient stock for product '{productId}'. " +
                $"Requested: {requestedQuantity}, Available: {availableQuantity}.");
        }

        return new SalesBillBatchAllocationResult
        {
            ProductId = productId,
            RequestedQuantity = requestedQuantity,
            Allocations = allocations,
            HighestCostPrice = allocations.Max(
                allocation => allocation.CostPrice)
        };
    }
}

internal sealed class SalesBillBatchAllocationResult
{
    public string ProductId { get; init; } = string.Empty;

    public decimal RequestedQuantity { get; init; }

    public decimal HighestCostPrice { get; init; }

    public List<SalesBillBatchAllocation> Allocations { get; init; } = [];
}

internal sealed class SalesBillBatchAllocation
{
    public Guid BatchId { get; init; }

    public DateTime PurchaseDate { get; init; }

    public decimal CostPrice { get; init; }

    public decimal AvailableQuantity { get; init; }

    public decimal Quantity { get; init; }

    public byte[] StockRowVersion { get; init; } = [];
}
