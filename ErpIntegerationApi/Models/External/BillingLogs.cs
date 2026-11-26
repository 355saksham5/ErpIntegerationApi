namespace ErpIntegerationApi.Models.External
{
    internal class BillingLogs
    {
        public Guid BillingLogId { get; set; }
        public Guid TenantId { get; set; }
        public string BillId { get; set; }
        public Guid TenantUserId { get; set; } // User who purchased
        public string BillData { get; set; } // JSON data of the bill
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    }
}
