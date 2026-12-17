using ErpIntegerationApi.Models.Dtos;

namespace ErpIntegerationApi.Business
{
    public interface IProductInventoryService
    {
        Task<IEnumerable<ProductInventoryDto>> GetByCategoryAsync(
            Guid tenantId,
            Guid categoryId,
            CancellationToken cancellationToken);

        Task<IEnumerable<ProductBatchInventoryDto>> GetBatchesByProductAsync(
            Guid tenantId,
            string productId,
            CancellationToken cancellationToken);
    }
}
