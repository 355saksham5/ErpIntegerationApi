using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

internal interface IMarginDataRepository
{
    Task<MarginData?> GetByProductAsync(Guid tenantId, string productId);

    Task<MarginData?> GetByIdAsync(Guid tenantId, Guid id);

    Task<MarginData> CreateAsync(MarginData margin, IDbTransaction? transaction = null);

    Task<byte[]?> UpdateAsync(MarginData margin, IDbTransaction? transaction = null);

    Task<bool> DeleteAsync(Guid tenantId, string productId, Guid id, byte[] rowVersion,
        IDbTransaction? transaction = null);
}