namespace ErpIntegerationApi.Models.Dtos
{
    public class ProductMarginDto
    {
        public decimal? MarginAdmin { get; set; }

        public decimal? MarginSalesman { get; set; }

        public decimal? MarginDiamondRetailer { get; set; }

        public decimal? MarginGoldRetailer { get; set; }

        public decimal? MarginSilverRetailer { get; set; }

        public decimal? MarginCustomer { get; set; }

        public byte[]? RowVersion { get; set; }
    }
}
