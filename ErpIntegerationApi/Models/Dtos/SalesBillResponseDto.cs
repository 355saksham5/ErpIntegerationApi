using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Models.Dtos;

/// <summary>
/// Saved sales bill response for internal billing operations.
/// </summary>
public sealed class SalesBillResponseDto
{
    public Guid BillingLogId { get; set; }

    public string BillSerialNumber { get; set; } = string.Empty;

    public string TenantName { get; set; } = string.Empty;

    public string CustomerName { get; set; } = string.Empty;

    public string CustomerType { get; set; } = string.Empty;

    public DateOnly BillDate { get; set; }

    public List<SalesBillItemResponseDto> Items { get; set; } = [];

    public decimal GrandTotal { get; set; }

    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Consolidated product row. Pricing uses the highest CP among
/// the FIFO batches allocated to this product line.
/// </summary>
public sealed class SalesBillItemResponseDto
{
    public int RowNumber { get; set; }

    public string ProductId { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    public MetricEnum Unit { get; set; }

    // Internal billing information. Never print these fields.
    public decimal CostPrice { get; set; }

    public decimal MarginPercent { get; set; }

    // Customer-facing pricing.
    public decimal SellingPrice { get; set; }

    public decimal Total { get; set; }

    // Internal FIFO allocation history.
    public List<SalesBillBatchAllocationResponseDto> BatchAllocations { get; set; } = [];
}

/// <summary>
/// Records the quantity and CP taken from each FIFO batch.
/// </summary>
public sealed class SalesBillBatchAllocationResponseDto
{
    public Guid BatchId { get; set; }

    public DateTime PurchaseDate { get; set; }

    public decimal Quantity { get; set; }

    public decimal CostPrice { get; set; }
}
