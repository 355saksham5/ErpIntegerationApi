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
}