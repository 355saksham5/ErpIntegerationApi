using ErpIntegerationApi.Models.Dtos;

namespace ErpIntegerationApi.Business;

public interface ISalesBillingService
{
    /// <summary>
    /// Creates and saves a sales bill in BillingLogs.
    /// Must be idempotent to prevent duplicate bills.
    /// </summary>
    Task<SalesBillResponseDto> CreateBillAsync(
        CreateSalesBillRequestDto request,
        CancellationToken cancellationToken);

    /// <summary>
    /// Retrieves an existing saved bill for printing or viewing.
    /// </summary>
    Task<SalesBillResponseDto?> GetBillByIdAsync(
        Guid billingLogId,
        CancellationToken cancellationToken);
}