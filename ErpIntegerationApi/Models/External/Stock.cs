namespace ErpIntegerationApi.Models.External;

internal class Stock
{
    public Guid StockId { get; set; }
    public Guid TenantId { get; set; }
    public string ProductId { get; set; } = string.Empty;
    public Guid BatchId { get; set; }
    public decimal AvailableQuantity { get; set; }
    public byte[] RowVersion { get; set; } = [];
}