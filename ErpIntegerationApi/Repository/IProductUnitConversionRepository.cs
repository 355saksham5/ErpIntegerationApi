using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

internal interface IProductUnitConversionRepository
{
    Task<IEnumerable<ProductUnitConversion>> GetByProductAsync(Guid tenantId, string productId);

    Task<ProductUnitConversion?> GetByIdAsync(Guid tenantId, Guid id);

    Task<Guid> CreateAsync(ProductUnitConversion conversion, IDbTransaction? transaction = null);

    Task<bool> UpdateAsync(ProductUnitConversion conversion, IDbTransaction? transaction = null);

    Task<bool> DeleteAsync(Guid tenantId, string productId, Guid id, IDbTransaction? transaction = null);
}