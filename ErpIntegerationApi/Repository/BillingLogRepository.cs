using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

internal class BillingLogRepository : IBillingLogRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public BillingLogRepository(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager;
    }

    public async Task<IEnumerable<BillingLogs>> GetAllAsync(Guid tenantId)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QueryAsync<BillingLogs>(
            BillingLogQueries.GetAll,
            new { TenantId = tenantId });
    }

    public async Task<IEnumerable<BillingLogs>> GetByBillIdAsync(
        Guid tenantId,
        string billId)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QueryAsync<BillingLogs>(
            BillingLogQueries.GetByBillId,
            new
            {
                TenantId = tenantId,
                BillId = billId
            });
    }

    public async Task<BillingLogs?> GetByIdAsync(
        Guid tenantId,
        Guid billingLogId)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<BillingLogs>(
            BillingLogQueries.GetById,
            new
            {
                TenantId = tenantId,
                BillingLogId = billingLogId
            });
    }

    public async Task<IEnumerable<BillingLogs>> GetByTenantUserAsync(
        Guid tenantId,
        Guid tenantUserId)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QueryAsync<BillingLogs>(
            BillingLogQueries.GetByTenantUser,
            new
            {
                TenantId = tenantId,
                TenantUserId = tenantUserId
            });
    }

    public async Task<BillingLogs> CreateAsync(
        BillingLogs billingLog,
        IDbTransaction? transaction = null)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        var generatedValues = await connection.QuerySingleAsync<BillingLogs>(
            BillingLogQueries.Create,
            billingLog,
            transaction);

        billingLog.BillingLogId = generatedValues.BillingLogId;
        billingLog.CreatedAt = generatedValues.CreatedAt;

        return billingLog;
    }
}