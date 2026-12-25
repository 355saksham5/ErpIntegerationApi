using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;

namespace ErpIntegerationApi.Business;

public interface IProductService
{
    Task<Product?> CreateAsync(
        Guid tenantId,
        Guid categoryId,
        CreateProductRequestDto request,
        CancellationToken cancellationToken);

    Task<bool> UpdateAsync(
        Guid tenantId,
        string productId,
        UpdateProductRequestDto request,
        CancellationToken cancellationToken);

    Task<bool> UpdateInventoryAsync(
        Guid tenantId,
        string productId,
        UpdateProductInventoryRequestDto request,
        CancellationToken cancellationToken);

    Task<bool> DeleteAsync(
        Guid tenantId,
        string productId,
        byte[] rowVersion,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ProductUnitConversionDto>> GetUnitConversionsAsync(
        Guid tenantId,
        string productId,
        CancellationToken cancellationToken);
}