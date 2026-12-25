using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

public interface IMarginDataRepository
{
    Task<MarginData?> GetByProductAsync(
        Guid tenantId,
        string productId,
        IDbTransaction? transaction = null);

    Task<MarginData?> GetByIdAsync(Guid id);

    Task<MarginData> CreateAsync(
        MarginData margin,
        IDbTransaction? transaction = null);

    Task<byte[]?> UpdateAsync(
        MarginData margin,
        IDbTransaction? transaction = null);

    Task<bool> DeleteAsync(
        Guid tenantId,
        string productId,
        Guid id,
        byte[] rowVersion,
        IDbTransaction? transaction = null);
}