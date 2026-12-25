using System.Data;

namespace ErpIntegerationApi.Repository;

public interface ITenantBillSequenceRepository
{
    Task<long> AllocateNextAsync(
        Guid tenantId,
        IDbTransaction transaction);
}