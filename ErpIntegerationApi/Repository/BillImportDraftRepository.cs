using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.Internal;
using System.Data;
using System.Data.Common;

namespace ErpIntegerationApi.Repository;

internal sealed class BillImportDraftRepository : IBillImportDraftRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public BillImportDraftRepository(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager
            ?? throw new ArgumentNullException(nameof(connectionManager));
    }

    public async Task<BillImportDraft> CreateAsync(
        BillImportDraft draft,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(draft);

        var connection = await GetConnectionAsync(transaction);

        var generatedValues = await connection.QuerySingleAsync<BillImportDraft>(
            BillImportDraftQueries.Create,
            draft,
            transaction: transaction);

        draft.ImportDraftId = generatedValues.ImportDraftId;
        draft.CreatedAt = generatedValues.CreatedAt;
        draft.RowVersion = generatedValues.RowVersion;

        return draft;
    }

    public async Task<BillImportDraft?> GetByIdAsync(
        Guid tenantId,
        Guid importDraftId,
        IDbTransaction? transaction = null)
    {
        var connection = await GetConnectionAsync(transaction);

        return await connection.QuerySingleOrDefaultAsync<BillImportDraft>(
            BillImportDraftQueries.GetById,
            new
            {
                TenantId = tenantId,
                ImportDraftId = importDraftId
            },
            transaction: transaction);
    }

    public async Task<bool> UpdateAsync(
        BillImportDraft draft,
        IDbTransaction? transaction = null)
    {
        ArgumentNullException.ThrowIfNull(draft);

        var connection = await GetConnectionAsync(transaction);

        var updatedRowVersion =
            await connection.QuerySingleOrDefaultAsync<byte[]>(
                BillImportDraftQueries.Update,
                draft,
                transaction: transaction);

        if (updatedRowVersion is null)
        {
            return false;
        }

        draft.RowVersion = updatedRowVersion;
        return true;
    }

    public async Task<bool> UpdateStatusAsync(
        Guid tenantId,
        Guid importDraftId,
        BillImportDraftStatus status,
        DateTime? confirmedAt = null,
        IDbTransaction? transaction = null)
    {
        var connection = await GetConnectionAsync(transaction);

        var affectedRows = await connection.ExecuteAsync(
            BillImportDraftQueries.UpdateStatus,
            new
            {
                TenantId = tenantId,
                ImportDraftId = importDraftId,
                Status = status,
                ConfirmedAt = confirmedAt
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
