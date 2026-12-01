using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

internal interface ICategoryRepository
{
    Task<IEnumerable<Category>> GetAllAsync(Guid tenantId);

    Task<Category?> GetByIdAsync(Guid tenantId, Guid categoryId);

    Task<int> CreateAsync(Category category, IDbTransaction? transaction = null);

    Task<bool> UpdateAsync(Category category, IDbTransaction? transaction = null);

    Task<bool> DeleteAsync(Guid tenantId, Guid categoryId, byte[] rowVersion,
        IDbTransaction? transaction = null);

    Task<bool> IncrementProductCountAsync(Guid tenantId, Guid categoryId,
        IDbTransaction transaction);

    Task<bool> DecrementProductCountAsync(Guid tenantId, Guid categoryId,
        IDbTransaction transaction);
}