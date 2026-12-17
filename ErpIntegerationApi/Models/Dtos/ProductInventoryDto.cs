namespace ErpIntegerationApi.Models.Dtos
{
    public class ProductInventoryDto
    {
        public string ProductId { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public string? ImagePath { get; set; }

        public string DefaultMetric { get; set; } = string.Empty;

        public decimal ReorderQuantity { get; set; }

        public decimal ProductSaleTillDate { get; set; }

        public decimal AvailableQuantity { get; set; }

        public decimal? Mrp { get; set; }

        public decimal? CostPrice { get; set; }

        public bool IsActive { get; set; }

        public byte[] RowVersion { get; set; } = [];

        public ProductMarginDto Margins { get; set; } = new();
    }
}
