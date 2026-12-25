using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

internal interface IBillingLogRepository
{
    Task<IEnumerable<BillingLogs>> GetAllAsync(Guid tenantId);

    Task<IEnumerable<BillingLogs>> GetByBillIdAsync(
        Guid tenantId,
        string billId);

    Task<BillingLogs?> GetByIdAsync(
        Guid tenantId,
        Guid billingLogId);

    Task<IEnumerable<BillingLogs>> GetByTenantUserAsync(
        Guid tenantId,
        Guid tenantUserId);

    Task<BillingLogs?> GetByRequestIdAsync(
        Guid tenantId,
        Guid requestId);

    Task<BillingLogs> CreateAsync(
        BillingLogs billingLog,
        IDbTransaction? transaction = null);

    Task<bool> UpdateBillDataAsync(
        Guid tenantId,
        Guid billingLogId,
        string billData,
        IDbTransaction? transaction = null);
}