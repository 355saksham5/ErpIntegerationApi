using ErpIntegerationApi.Models.Internal;
using System.Data;

namespace ErpIntegerationApi.Repository;

public interface IBillImportDraftRepository
{
    Task<BillImportDraft> CreateAsync(
        BillImportDraft draft,
        IDbTransaction? transaction = null);

    Task<BillImportDraft?> GetByIdAsync(
        Guid tenantId,
        Guid importDraftId,
        IDbTransaction? transaction = null);

    Task<bool> UpdateAsync(
        BillImportDraft draft,
        IDbTransaction? transaction = null);

    Task<bool> UpdateStatusAsync(
        Guid tenantId,
        Guid importDraftId,
        BillImportDraftStatus status,
        DateTime? confirmedAt = null,
        IDbTransaction? transaction = null);
}