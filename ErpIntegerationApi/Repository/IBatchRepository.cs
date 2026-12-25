using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

public interface IBatchRepository
{
    Task<IEnumerable<Batch>> GetAllAsync(Guid tenantId);

    Task<IEnumerable<Batch>> GetByProductAsync(
        Guid tenantId,
        string productId,
        IDbTransaction? transaction = null);

    Task<Batch?> GetByIdAsync(
        Guid tenantId,
        Guid batchId);

    Task<Batch> CreateAsync(
        Batch batch,
        IDbTransaction? transaction = null);

    Task<byte[]?> UpdateAsync(
        Batch batch,
        IDbTransaction? transaction = null);
}