using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

public interface ICategoryRepository
{
    Task<IEnumerable<Category>> GetAllAsync(
        Guid tenantId,
        IDbTransaction? transaction = null);

    Task<Category?> GetByNameAsync(
        Guid tenantId,
        string categoryName,
        IDbTransaction? transaction = null);

    Task<int> CreateAsync(
        Category category,
        IDbTransaction? transaction = null);

    Task<bool> UpdateAsync(
        Category category,
        IDbTransaction? transaction = null);

    Task<bool> DeleteAsync(
        Guid tenantId,
        string categoryName,
        byte[] rowVersion,
        IDbTransaction? transaction = null);

    Task<bool> IncrementProductCountAsync(
        Guid tenantId,
        Guid categoryId,
        IDbTransaction transaction);

    Task<bool> DecrementProductCountAsync(
        Guid tenantId,
        Guid categoryId,
        IDbTransaction transaction);
}
