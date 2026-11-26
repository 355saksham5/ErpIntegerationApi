namespace ErpIntegerationApi.Models.External
{
    internal class Tenant
    {
        public Guid TenantId { get; set; }
        public string Name { get; set; }
        public string Address { get; set; }
        public bool IsActive { get; set; } = true;  
    }
}
