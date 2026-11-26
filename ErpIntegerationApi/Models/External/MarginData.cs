namespace ErpIntegerationApi.Models.External
{
    public class MarginData
    {
        public Guid Id { get; set; }
        public string ProductId { get; set; }
        public Guid TenantId { get; set; }
        public decimal MarginAdmin { get; set; } = 0;
        public decimal MarginSalesman { get; set; } = 0;
        public decimal MarginDiamondRetailer { get; set; } = 0;
        public decimal MarginGoldRetailer { get; set; } = 0;
        public decimal MarginSilverRetailer { get; set; } = 0;
        public decimal MarginCustomer { get; set; } = 0;
        public byte[] RowVersion { get; set; } = [];
    }
}
