using ErpIntegerationApi.Models.External;
using System.Data;
using ErpIntegerationApi.Models.Dtos;

namespace ErpIntegerationApi.Business
{
    public interface IMarginDataService
    {
        Task<MarginData?> GetByProductIdAsync(Guid tenantId, string productId);
        Task<byte[]?> UpdateAsync(Guid tenantId, Guid productId, MarginDataRequestDto margin);
    }
}
