namespace ErpIntegerationApi.Models.External
{
    internal class Batch
    {
        public Guid BatchId { get; set; }
        public string ProductId { get; set; }
        public Guid TenantId { get; set; }
        public DateTime? ExpiryDate { get; set; }
        public DateTime PurchaseDate { get; set; } = DateTime.Now;
        public decimal Weight { get; set; }
        public decimal Mrp { get; set; }
        public decimal CostPrice { get; set; } = 0;
        public byte[] RowVersion { get; set; } = [];
    }
}
