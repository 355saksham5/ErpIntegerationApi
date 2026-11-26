namespace ErpIntegerationApi.Models.Internal
{
    internal class BillItem
    {
        public string ProductName { get; set; }
        public decimal Quantity { get; set; }
        public MetricEnum QuantityMetric { get; set; }
        public decimal Rate { get; set; }
        public decimal Amount { get; set; }
    }
}
