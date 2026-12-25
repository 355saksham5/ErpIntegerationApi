using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;
using System.Data;

namespace ErpIntegerationApi.Repository;

internal class BillingLogRepository : IBillingLogRepository
{
    private const string UpdateBillDataSql = @"
        UPDATE dbo.BillingLogs
        SET BillData = @BillData
        WHERE TenantId = @TenantId
          AND BillingLogId = @BillingLogId;";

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

    public async Task<BillingLogs?> GetByRequestIdAsync(
        Guid tenantId,
        Guid requestId)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<BillingLogs>(
            BillingLogQueries.GetByRequestId,
            new
            {
                TenantId = tenantId,
                RequestId = requestId
            });
    }

    public async Task<BillingLogs> CreateAsync(
        BillingLogs billingLog,
        IDbTransaction? transaction = null)
    {
        var connection = transaction?.Connection
            ?? await _connectionManager.GetConnectionAsync();

        var generatedValues = await connection.QuerySingleAsync<BillingLogs>(
            BillingLogQueries.Create,
            billingLog,
            transaction);

        billingLog.BillingLogId = generatedValues.BillingLogId;
        billingLog.CreatedAt = generatedValues.CreatedAt;

        return billingLog;
    }

    public async Task<bool> UpdateBillDataAsync(
        Guid tenantId,
        Guid billingLogId,
        string billData,
        IDbTransaction? transaction = null)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant ID is required.", nameof(tenantId));

        if (billingLogId == Guid.Empty)
            throw new ArgumentException("Billing log ID is required.", nameof(billingLogId));

        if (string.IsNullOrWhiteSpace(billData))
            throw new ArgumentException("Bill data is required.", nameof(billData));

        var connection = transaction?.Connection
            ?? await _connectionManager.GetConnectionAsync();

        var affectedRows = await connection.ExecuteAsync(
            UpdateBillDataSql,
            new
            {
                TenantId = tenantId,
                BillingLogId = billingLogId,
                BillData = billData
            },
            transaction);

        return affectedRows == 1;
    }
}
