using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;
using System.Data;
using System.Data.Common;

namespace ErpIntegerationApi.Repository;

internal sealed class TenantRepository : ITenantRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public TenantRepository(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager
            ?? throw new ArgumentNullException(nameof(connectionManager));
    }

    public async Task<IEnumerable<Tenant>> GetAllAsync()
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QueryAsync<Tenant>(
            TenantQueries.GetAll);
    }

    public async Task<Tenant?> GetByIdAsync(Guid tenantId)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<Tenant>(
            TenantQueries.GetById,
            new { TenantId = tenantId });
    }

    public async Task<Guid> CreateAsync(
        Tenant tenant,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(tenant);

        var connection = await GetConnectionAsync(transaction);

        return await connection.QuerySingleAsync<Guid>(
            TenantQueries.Create,
            tenant,
            transaction: transaction);
    }

    public async Task<bool> UpdateAsync(
        Tenant tenant,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(tenant);

        var connection = await GetConnectionAsync(transaction);

        var affectedRows = await connection.ExecuteAsync(
            TenantQueries.Update,
            tenant,
            transaction: transaction);

        return affectedRows > 0;
    }

    public async Task<bool> DeleteAsync(
        Guid tenantId,
        IDbTransaction? transaction = null)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException(
                "Tenant ID cannot be empty.",
                nameof(tenantId));
        }

        var connection = await GetConnectionAsync(transaction);

        var affectedRows = await connection.ExecuteAsync(
            TenantQueries.Delete,
            new { TenantId = tenantId },
            transaction: transaction);

        return affectedRows > 0;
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
