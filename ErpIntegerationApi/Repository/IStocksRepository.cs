using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

public interface IStocksRepository
{
    Task<IEnumerable<Stock>> GetByProductAsync(
        Guid tenantId,
        string productId,
        IDbTransaction? transaction = null);

    Task<Stock?> GetByBatchAsync(
        Guid tenantId,
        string productId,
        Guid batchId,
        IDbTransaction? transaction = null);

    Task<int> CreateAsync(
        Stock stock,
        IDbTransaction? transaction = null);

    Task<Stock?> GetForUpdateAsync(
        Guid tenantId,
        string productId,
        Guid batchId,
        IDbTransaction transaction);

    Task<bool> UpdateQuantityAsync(
        Stock stock,
        IDbTransaction transaction);

    Task<bool> DeductQuantityAsync(
        Guid tenantId,
        string productId,
        Guid batchId,
        decimal quantity,
        byte[] rowVersion,
        IDbTransaction transaction);

    Task<bool> AddQuantityAsync(
        Guid tenantId,
        string productId,
        Guid batchId,
        decimal quantity,
        byte[] rowVersion,
        IDbTransaction transaction);

    Task<int> DeleteIfZeroAsync(
        Guid tenantId,
        string productId,
        Guid batchId,
        IDbTransaction transaction);
}