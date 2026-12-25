namespace ErpIntegerationApi.Models.Dtos;

public class ProductBatchInventoryDto
{
    public Guid BatchId { get; set; }

    public DateTime? ExpiryDate { get; set; }

    public DateTime PurchaseDate { get; set; }

    public decimal Weight { get; set; }

    public decimal Mrp { get; set; }

    public decimal CostPrice { get; set; }

    public decimal AvailableQuantity { get; set; }

    // SQL rowversion for the batch record.
    public byte[] RowVersion { get; set; } = [];

    // SQL rowversion for the stock record.
    public byte[]? StockRowVersion { get; set; }
}