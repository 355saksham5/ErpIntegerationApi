using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.Internal;
using System.Data;

namespace ErpIntegerationApi.Repository;

internal sealed class BillImportDraftRepository : IBillImportDraftRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public BillImportDraftRepository(
        IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager
            ?? throw new ArgumentNullException(nameof(connectionManager));
    }

    public async Task<BillImportDraft> CreateAsync(
        BillImportDraft draft,
        IDbTransaction? transaction = null)
    {
        var connection = await _connectionManager.GetConnectionAsync();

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
        var connection = await _connectionManager.GetConnectionAsync();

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
        var connection = await _connectionManager.GetConnectionAsync();

        var updatedRowVersion =
            await connection.QuerySingleOrDefaultAsync<byte[]>(
                BillImportDraftQueries.Update,
                draft,
                transaction: transaction);

        if (updatedRowVersion == null)
            return false;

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
        var connection = await _connectionManager.GetConnectionAsync();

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
}
