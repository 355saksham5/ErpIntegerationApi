using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

internal interface IBillingLogRepository
{
    Task<IEnumerable<BillingLogs>> GetAllAsync(
        Guid tenantId,
        IDbTransaction? transaction = null);

    Task<IEnumerable<BillingLogs>> GetByBillIdAsync(
        Guid tenantId,
        string billId,
        IDbTransaction? transaction = null);

    Task<BillingLogs?> GetByIdAsync(
        Guid tenantId,
        Guid billingLogId,
        IDbTransaction? transaction = null);

    Task<IEnumerable<BillingLogs>> GetByTenantUserAsync(
        Guid tenantId,
        Guid tenantUserId,
        IDbTransaction? transaction = null);

    Task<BillingLogs?> GetByRequestIdAsync(
        Guid tenantId,
        Guid requestId,
        IDbTransaction? transaction = null);

    Task<BillingLogs> CreateAsync(
        BillingLogs billingLog,
        IDbTransaction? transaction = null);

    Task<bool> UpdateBillDataAsync(
        Guid tenantId,
        Guid billingLogId,
        string billData,
        IDbTransaction? transaction = null);
}
