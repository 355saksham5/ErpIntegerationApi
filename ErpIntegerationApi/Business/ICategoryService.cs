using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Business;

public interface ICategoryService
{
    Task<IEnumerable<Category>> GetAllCategoryOfTenantAsync(
        Guid tenantId,
        CancellationToken cancellationToken);

    Task<Category?> GetOrCreateAsync(
        Guid tenantId,
        CreateCategoryDto request,
        CancellationToken cancellationToken);

    Task<bool> UpdateCategoryAsync(
        string originalCategoryName,
        Category category,
        CancellationToken cancellationToken,
        IDbTransaction? transaction = null);

    Task<bool> DeleteCategoryAsync(
        Guid tenantId,
        string categoryName,
        byte[] rowVersion,
        CancellationToken cancellationToken,
        IDbTransaction? transaction = null);
}