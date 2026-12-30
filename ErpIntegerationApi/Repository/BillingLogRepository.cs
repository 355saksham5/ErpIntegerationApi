using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;
using System.Data;
using System.Data.Common;

namespace ErpIntegerationApi.Repository;

internal sealed class BillingLogRepository : IBillingLogRepository
{
    private const string UpdateBillDataSql = @"
        UPDATE dbo.BillingLogs
        SET BillData = @BillData
        WHERE TenantId = @TenantId
          AND BillingLogId = @BillingLogId;";

    private readonly IDbConnectionManager _connectionManager;

    public BillingLogRepository(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager
            ?? throw new ArgumentNullException(nameof(connectionManager));
    }

    public async Task<IEnumerable<BillingLogs>> GetAllAsync(
        Guid tenantId,
        IDbTransaction? transaction = null)
    {
        var connection = await GetConnectionAsync(transaction);

        return await connection.QueryAsync<BillingLogs>(
            BillingLogQueries.GetAll,
            new { TenantId = tenantId },
            transaction: transaction);
    }

    public async Task<IEnumerable<BillingLogs>> GetByBillIdAsync(
        Guid tenantId,
        string billId,
        IDbTransaction? transaction = null)
    {
        var connection = await GetConnectionAsync(transaction);

        return await connection.QueryAsync<BillingLogs>(
            BillingLogQueries.GetByBillId,
            new
            {
                TenantId = tenantId,
                BillId = billId
            },
            transaction: transaction);
    }

    public async Task<BillingLogs?> GetByIdAsync(
        Guid tenantId,
        Guid billingLogId,
        IDbTransaction? transaction = null)
    {
        var connection = await GetConnectionAsync(transaction);

        return await connection.QuerySingleOrDefaultAsync<BillingLogs>(
            BillingLogQueries.GetById,
            new
            {
                TenantId = tenantId,
                BillingLogId = billingLogId
            },
            transaction: transaction);
    }

    public async Task<IEnumerable<BillingLogs>> GetByTenantUserAsync(
        Guid tenantId,
        Guid tenantUserId,
        IDbTransaction? transaction = null)
    {
        var connection = await GetConnectionAsync(transaction);

        return await connection.QueryAsync<BillingLogs>(
            BillingLogQueries.GetByTenantUser,
            new
            {
                TenantId = tenantId,
                TenantUserId = tenantUserId
            },
            transaction: transaction);
    }

    public async Task<BillingLogs?> GetByRequestIdAsync(
        Guid tenantId,
        Guid requestId,
        IDbTransaction? transaction = null)
    {
        var connection = await GetConnectionAsync(transaction);

        return await connection.QuerySingleOrDefaultAsync<BillingLogs>(
            BillingLogQueries.GetByRequestId,
            new
            {
                TenantId = tenantId,
                RequestId = requestId
            },
            transaction: transaction);
    }

    public async Task<BillingLogs> CreateAsync(
        BillingLogs billingLog,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(billingLog);

        var connection = await GetConnectionAsync(transaction);

        var generatedValues = await connection.QuerySingleAsync<BillingLogs>(
            BillingLogQueries.Create,
            billingLog,
            transaction: transaction);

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
        {
            throw new ArgumentException("Tenant ID is required.", nameof(tenantId));
        }

        if (billingLogId == Guid.Empty)
        {
            throw new ArgumentException("Billing log ID is required.", nameof(billingLogId));
        }

        if (string.IsNullOrWhiteSpace(billData))
        {
            throw new ArgumentException("Bill data is required.", nameof(billData));
        }

        var connection = await GetConnectionAsync(transaction);

        var affectedRows = await connection.ExecuteAsync(
            UpdateBillDataSql,
            new
            {
                TenantId = tenantId,
                BillingLogId = billingLogId,
                BillData = billData
            },
            transaction: transaction);

        return affectedRows == 1;
    }

    private async Task<DbConnection> GetConnectionAsync(
        IDbTransaction? transaction)
    {
        if (transaction is null)
        {
            return await _connectionManager.GetConnectionAsync();
        }

        if (transaction.Connection is not DbConnection connection)
        {
            throw new InvalidOperationException(
                "The supplied transaction is not associated with an active database connection.");
        }

        if (connection.State != ConnectionState.Open)
        {
            throw new InvalidOperationException(
                "The connection associated with the supplied transaction is not open.");
        }

        return connection;
    }
}
