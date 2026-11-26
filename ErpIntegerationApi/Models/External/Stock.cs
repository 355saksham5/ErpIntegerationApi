namespace ErpIntegerationApi.Models.External
{
    internal class Stock
    {
        public Guid StockId { get; set; }
        public Guid TenantId { get; set; }
        public string ProductId { get; set; }
        public string BatchId { get; set; }
        public decimal AvailableQuantity { get; set; }
        public byte[] RowVersion { get; set; } = [];
    }
}
