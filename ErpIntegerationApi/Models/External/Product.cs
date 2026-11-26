using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Models.External
{
    internal class Product
    {
        public string ProductId { get; set; } = string.Empty;
        public string Name { get; set; }
        public MetricEnum DefaultMetric { get; set; } = MetricEnum.pcs;
        public List<MetricEnum> PossibleMetrics { get; set; } = [];
        public string? ImagePath { get; set; }
        public decimal ReorderQuantity { get; set; } // This property indicates the quantity at which the product should be reordered.
        public Guid TenantId { get; set; } // This is unique identifier for the tenant/portal user to which the product belongs.
        public Guid CategoryId { get; set; }
        public decimal ProductSaleTillDate { get; set; } = 0;
        public bool IsActive { get; set; } = true;
        public byte[] RowVersion { get; set; } = [];
    }
}
