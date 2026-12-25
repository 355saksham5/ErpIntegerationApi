namespace ErpIntegerationApi.Models.Dtos;

public sealed class UpdateProductBatchInventoryRequestDto
{
    // Null or Guid.Empty means create a new batch.
    public Guid? BatchId { get; set; }

    public DateTime? ExpiryDate { get; set; }

    public DateTime PurchaseDate { get; set; }

    public decimal Weight { get; set; }

    public decimal Mrp { get; set; }

    public decimal CostPrice { get; set; }

    public decimal AvailableQuantity { get; set; }

    // Required when updating an existing batch.
    public byte[]? RowVersion { get; set; }

    // Required when updating an existing stock record.
    // Null means that the stock record does not yet exist.
    public byte[]? StockRowVersion { get; set; }
}