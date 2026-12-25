using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Models.Dtos;

/// <summary>
/// Customer-facing invoice data.
/// Internal pricing and inventory details are intentionally excluded.
/// </summary>
public sealed class SalesInvoicePrintDto
{
    public string TenantName { get; set; } = string.Empty;

    public string BillSerialNumber { get; set; } = string.Empty;

    public DateOnly BillDate { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public List<SalesInvoicePrintItemDto> Items { get; set; } = [];

    public decimal GrandTotal { get; set; }
}

public sealed class SalesInvoicePrintItemDto
{
    public int RowNumber { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    public MetricEnum Unit { get; set; }

    public decimal SellingPrice { get; set; }

    public decimal Total { get; set; }
}