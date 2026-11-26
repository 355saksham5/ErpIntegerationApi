using ErpIntegerationApi.Models.Internal;

namespace ErpIntegerationApi.Models.External
{
    internal class TenantUser
    {
        public Guid Id { get; set; }
        public Guid TenantId { get; set; }
        public string UserId { get; set; }
        public UserTypeEnum UserType { get; set; } = UserTypeEnum.SilverRetailer;
        public decimal TotalCreditAmount { get; set; } = 0;
        public bool ShouldBePromoted { get; set; } = false; // This property indicates whether the user should be promoted to a higher user type based on certain criteria.
        public byte[] RowVersion { get; set; } = [];
    }
}
