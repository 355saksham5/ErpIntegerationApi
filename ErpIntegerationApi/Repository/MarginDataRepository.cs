using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;
using System.Data;
using System.Data.Common;

namespace ErpIntegerationApi.Repository;

internal sealed class MarginDataRepository : IMarginDataRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public MarginDataRepository(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager
            ?? throw new ArgumentNullException(nameof(connectionManager));
    }

    public async Task<MarginData?> GetByProductAsync(
        Guid tenantId,
        string productId,
        IDbTransaction? transaction = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);

        var connection = await GetConnectionAsync(transaction);

        return await connection.QuerySingleOrDefaultAsync<MarginData>(
            MarginQueries.GetByProduct,
            new
            {
                TenantId = tenantId,
                ProductId = productId
            },
            transaction: transaction);
    }

    public async Task<MarginData?> GetByIdAsync(Guid id)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<MarginData>(
            MarginQueries.GetById,
            new { Id = id });
    }

    public async Task<MarginData> CreateAsync(
        MarginData margin,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(margin);

        var connection = await GetConnectionAsync(transaction);

        var generatedValues = await connection.QuerySingleAsync<MarginData>(
            MarginQueries.Create,
            margin,
            transaction: transaction);

        margin.Id = generatedValues.Id;
        margin.RowVersion = generatedValues.RowVersion;

        return margin;
    }

    public async Task<byte[]?> UpdateAsync(
        MarginData margin,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(margin);

        var connection = await GetConnectionAsync(transaction);

        return await connection.QuerySingleOrDefaultAsync<byte[]>(
            MarginQueries.Update,
            margin,
            transaction: transaction);
    }

    public async Task<bool> DeleteAsync(
        Guid tenantId,
        string productId,
        Guid id,
        byte[] rowVersion,
        IDbTransaction? transaction = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);
        ArgumentNullException.ThrowIfNull(rowVersion);

        var connection = await GetConnectionAsync(transaction);

        var affectedRows = await connection.ExecuteAsync(
            MarginQueries.Delete,
            new
            {
                TenantId = tenantId,
                ProductId = productId,
                Id = id,
                RowVersion = rowVersion
            },
            transaction: transaction);

        return affectedRows > 0;
    }

    /// <summary>
    /// Uses the connection that owns the supplied transaction.
    /// The repository borrows transaction-owned resources and never
    /// opens, closes or disposes them. Without a transaction, the
    /// scoped connection manager supplies the connection.
    /// </summary>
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
