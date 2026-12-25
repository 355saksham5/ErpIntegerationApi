using ErpIntegerationApi.Repository;
using System.Data;

namespace ErpIntegerationApi.Business;

internal sealed class SalesBillStockDeductor
{
    private readonly IStocksRepository _stocksRepository;

    public SalesBillStockDeductor(IStocksRepository stocksRepository)
    {
        _stocksRepository = stocksRepository
            ?? throw new ArgumentNullException(nameof(stocksRepository));
    }

    public async Task DeductAsync(
        Guid tenantId,
        SalesBillBatchAllocationResult allocation,
        IDbTransaction transaction)
    {
        ArgumentNullException.ThrowIfNull(allocation);
        ArgumentNullException.ThrowIfNull(transaction);

        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException(
                "Tenant ID cannot be empty.",
                nameof(tenantId));
        }

        if (allocation.Allocations.Count == 0)
        {
            throw new InvalidOperationException(
                "No batch allocations were supplied.");
        }

        foreach (var batchAllocation in allocation.Allocations)
        {
            var stock = await _stocksRepository.GetForUpdateAsync(
                tenantId,
                allocation.ProductId,
                batchAllocation.BatchId,
                transaction);

            if (stock is null)
            {
                throw new InvalidOperationException(
                    $"Stock entry for batch '{batchAllocation.BatchId}' no longer exists.");
            }

            if (stock.AvailableQuantity < batchAllocation.Quantity)
            {
                throw new InvalidOperationException(
                    $"Insufficient stock in batch '{batchAllocation.BatchId}'. " +
                    "The inventory may have changed during billing.");
            }

            var deducted = await _stocksRepository.DeductQuantityAsync(
                tenantId,
                allocation.ProductId,
                batchAllocation.BatchId,
                batchAllocation.Quantity,
                stock.RowVersion,
                transaction);

            if (!deducted)
            {
                throw new InvalidOperationException(
                    $"Stock deduction failed for batch '{batchAllocation.BatchId}'. " +
                    "Please retry the bill.");
            }

            var updatedStock = await _stocksRepository.GetForUpdateAsync(
                tenantId,
                allocation.ProductId,
                batchAllocation.BatchId,
                transaction);

            if (updatedStock is not null &&
                updatedStock.AvailableQuantity == 0)
            {
                await _stocksRepository.DeleteIfZeroAsync(
                    tenantId,
                    allocation.ProductId,
                    batchAllocation.BatchId,
                    transaction);
            }
        }
    }
}
