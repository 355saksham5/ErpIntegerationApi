using Dapper;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using System.Data;
using System.Data.Common;

namespace ErpIntegerationApi.Repository;

internal sealed class TenantBillSequenceRepository : ITenantBillSequenceRepository
{
    public TenantBillSequenceRepository()
    {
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

        return await connection.ExecuteScalarAsync<long>(
            new CommandDefinition(
                TenantBillSequenceQueries.AllocateNext,
                new { TenantId = tenantId },
                transaction: transaction));
    }
}
