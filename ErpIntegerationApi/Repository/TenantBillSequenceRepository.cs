
using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using System.Data;

namespace ErpIntegerationApi.Repository;

internal sealed class TenantBillSequenceRepository : ITenantBillSequenceRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public TenantBillSequenceRepository(
        IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager
            ?? throw new ArgumentNullException(nameof(connectionManager));
    }

    public async Task<long> AllocateNextAsync(
        Guid tenantId,
        IDbTransaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException(
                "Tenant ID cannot be empty.",
                nameof(tenantId));
        }

        var connection = await _connectionManager.GetConnectionAsync();

        if (!ReferenceEquals(transaction.Connection, connection))
        {
            throw new InvalidOperationException(
                "The supplied transaction does not belong to the current database connection.");
        }

        return await connection.ExecuteScalarAsync<long>(
            new CommandDefinition(
                TenantBillSequenceQueries.AllocateNext,
                new { TenantId = tenantId },
                transaction: transaction));
    }
}
