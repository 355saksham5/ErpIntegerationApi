namespace ErpIntegerationApi.Models.Dtos
{
    public class MarginDataRequestDto
    {
        public decimal? MarginAdmin { get; set; } = 0;
        public decimal? MarginSalesman { get; set; } = 0;
        public decimal? MarginDiamondRetailer { get; set; } = 0;
        public decimal? MarginGoldRetailer { get; set; } = 0;
        public decimal? MarginSilverRetailer { get; set; } = 0;
        public decimal? MarginCustomer { get; set; } = 0;
        public byte[]? RowVersion { get; set; } = [];
    }
}
