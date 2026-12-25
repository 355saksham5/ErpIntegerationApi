using ErpIntegerationApi.Models.Dtos;

namespace ErpIntegerationApi.Business;

public interface IBillImportService
{
    Task<BillImportPreviewDto> CreatePreviewAsync(
        Stream document,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default);

    Task<BillImportPreviewDto?> GetPreviewAsync(
        Guid importDraftId,
        CancellationToken cancellationToken = default);

    Task<bool> ConfirmImportAsync(
        Guid importDraftId,
        ConfirmBillImportRequestDto request,
        CancellationToken cancellationToken = default);
}