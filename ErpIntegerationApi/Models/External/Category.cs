namespace ErpIntegerationApi.Models.External;

internal class Category
{
    public Guid CategoryId { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ImagePath { get; set; }
    public int ProductCount { get; set; } = 0;
    public bool IsActive { get; set; } = true;
    public byte[] RowVersion { get; set; } = [];
}