using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Repository;

namespace ErpIntegerationApi.Business;

public sealed class ProductInventoryService : IProductInventoryService
{
    private readonly IProductRepository _productRepository;
    private readonly IBatchRepository _batchRepository;
    private readonly IStocksRepository _stocksRepository;
    private readonly IMarginDataRepository _marginDataRepository;

    public ProductInventoryService(
        IProductRepository productRepository,
        IBatchRepository batchRepository,
        IStocksRepository stocksRepository,
        IMarginDataRepository marginDataRepository)
    {
        _productRepository = productRepository;
        _batchRepository = batchRepository;
        _stocksRepository = stocksRepository;
        _marginDataRepository = marginDataRepository;
    }

    public async Task<IEnumerable<ProductInventoryDto>> GetByCategoryAsync(
        Guid tenantId,
        Guid categoryId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var products = await _productRepository.GetAllAsync(tenantId);

        var categoryProducts = products
            .Where(product => product.CategoryId == categoryId)
            .ToList();

        var result = new List<ProductInventoryDto>(categoryProducts.Count);

        foreach (var product in categoryProducts)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var batches = (await _batchRepository.GetByProductAsync(
                tenantId,
                product.ProductId)).ToList();

            var stocks = (await _stocksRepository.GetByProductAsync(
                tenantId,
                product.ProductId)).ToList();

            var margins = await _marginDataRepository.GetByProductAsync(
                tenantId,
                product.ProductId);

            var oldestBatch = batches
                .OrderBy(batch => batch.PurchaseDate)
                .FirstOrDefault();

            var availableQuantity = stocks.Sum(
                stock => stock.AvailableQuantity);

            result.Add(new ProductInventoryDto
            {
                ProductId = product.ProductId,
                Name = product.Name,
                ImagePath = product.ImagePath,
                DefaultMetric = product.DefaultMetric.ToString(),

                PossibleMetrics = product.PossibleMetrics
                    .Select(metric => metric.ToString())
                    .ToList(),

                ReorderQuantity = product.ReorderQuantity,
                ProductSaleTillDate = product.ProductSaleTillDate,
                AvailableQuantity = availableQuantity,
                Mrp = oldestBatch?.Mrp,
                CostPrice = oldestBatch?.CostPrice,
                IsActive = product.IsActive,
                RowVersion = product.RowVersion,

                Margins = new ProductMarginDto
                {
                    MarginAdmin = margins?.MarginAdmin,
                    MarginSalesman = margins?.MarginSalesman,
                    MarginDiamondRetailer = margins?.MarginDiamondRetailer,
                    MarginGoldRetailer = margins?.MarginGoldRetailer,
                    MarginSilverRetailer = margins?.MarginSilverRetailer,
                    MarginCustomer = margins?.MarginCustomer,
                    RowVersion = margins?.RowVersion
                }
            });
        }

        return result;
    }

    public async Task<IEnumerable<ProductBatchInventoryDto>> GetBatchesByProductAsync(
        Guid tenantId,
        string productId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var product = await _productRepository.GetByIdAsync(
            tenantId,
            productId);

        if (product is null)
        {
            return [];
        }

        var batches = await _batchRepository.GetByProductAsync(
            tenantId,
            productId);

        var stocks = await _stocksRepository.GetByProductAsync(
            tenantId,
            productId);

        var stockByBatch = stocks.ToDictionary(
            stock => stock.BatchId);

        return batches
            .OrderBy(batch => batch.PurchaseDate)
            .Select(batch =>
            {
                stockByBatch.TryGetValue(batch.BatchId, out var stock);

                return new ProductBatchInventoryDto
                {
                    BatchId = batch.BatchId,
                    ExpiryDate = batch.ExpiryDate,
                    PurchaseDate = batch.PurchaseDate,
                    Weight = batch.Weight,
                    Mrp = batch.Mrp,
                    CostPrice = batch.CostPrice,
                    AvailableQuantity = stock?.AvailableQuantity ?? 0,
                    RowVersion = batch.RowVersion,
                    StockRowVersion = stock?.RowVersion
                };
            })
            .ToList();
    }
}
