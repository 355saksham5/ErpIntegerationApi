namespace ErpIntegerationApi.Business;

public interface ITenantContext
{
    Guid TenantId { get; }

    Guid TenantUserId { get; }
}