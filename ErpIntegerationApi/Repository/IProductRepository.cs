using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

public interface IProductRepository
{
    Task<IEnumerable<Product>> GetAllAsync(Guid tenantId);

    Task<Product?> GetByIdAsync(
        Guid tenantId,
        string productId,
        IDbTransaction? transaction = null);

    Task<int> CreateAsync(
        Product product,
        IDbTransaction? transaction = null);

    Task<bool> UpdateAsync(
        Product product,
        IDbTransaction? transaction = null);

    Task<bool> DeleteAsync(
        Guid tenantId,
        string productId,
        byte[] rowVersion,
        IDbTransaction? transaction = null);
}