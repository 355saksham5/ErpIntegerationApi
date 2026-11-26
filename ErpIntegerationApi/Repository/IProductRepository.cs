using ErpIntegerationApi.Models.External;

namespace ErpIntegerationApi.Repository
{
    internal interface IProductRepository
    { 
        public Task<IEnumerable<Product>> GetAllAsync(Guid tenantId);
        public Task<Product?> GetByIdAsync(Guid tenantId, string productId);
        public Task<int> CreateAsync(Product product);
        public Task<bool> UpdateAsync(Product product);
        public Task<bool> DeleteAsync(Guid tenantId, string productId, byte[] rowVersion);
    }
}
