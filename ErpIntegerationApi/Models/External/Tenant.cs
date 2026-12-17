namespace ErpIntegerationApi.Models.External;

public class Tenant
{
    public Guid TenantId { get; set; } = Guid.NewGuid();
    public string Name { get; set; }
    public string Address { get; set; }
    public bool IsActive { get; set; } = true;
}