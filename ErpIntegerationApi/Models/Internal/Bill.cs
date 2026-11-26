using static ErpIntegerationApi.Helpers.Constants;
namespace ErpIntegerationApi.Models.Internal
{
    internal class Bill
    {
        public string BillId { get; set; }
        public string CustomerName { get; set; } = DefaultCustomer;
        public string Date { get; set; } = DateTime.Today.ToString("dd-MM-yyyy");
        public List<BillItem> BillItems { get; set; }
        public decimal TotalAmount { get; set; }
        public bool IsPaid { get; set; } = false;
    }
}
