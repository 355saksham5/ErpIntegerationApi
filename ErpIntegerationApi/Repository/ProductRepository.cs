using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;

namespace ErpIntegerationApi.Repository
{
    internal class ProductRepository : IProductRepository
    {
        private readonly IDbConnectionManager _connectionManager;

        public ProductRepository(IDbConnectionManager connectionManager)
        {
            _connectionManager = connectionManager;
        }

        #region Crud Operations

        public async Task<IEnumerable<Product>> GetAllAsync(
            Guid tenantId)
        {
            var connection =
                await _connectionManager.GetConnectionAsync();

            return await connection.QueryAsync<Product>(
                ProductQueries.GetAll,
                new { TenantId = tenantId });
        }

        public async Task<Product?> GetByIdAsync(Guid tenantId,
            string productId)
        {
            var connection =
                await _connectionManager.GetConnectionAsync();

            return await connection.QueryFirstOrDefaultAsync<Product>(
                ProductQueries.GetById,
                new
                {
                    TenantId = tenantId,
                    ProductId = productId
                });
        }

        public async Task<int> CreateAsync(Product product)
        {
            var connection =
                await _connectionManager.GetConnectionAsync();

            return await connection.ExecuteAsync(
                ProductQueries.Create,
                product);
        }

        public async Task<bool> UpdateAsync(Product product)
        {
            var connection =
                await _connectionManager.GetConnectionAsync();

            var affectedRows = await connection.ExecuteAsync(
                ProductQueries.Update,
                product);

            return affectedRows > 0;
        }

        public async Task<bool> DeleteAsync(Guid tenantId, string productId,
            byte[] rowVersion)
        {
            var connection =
                await _connectionManager.GetConnectionAsync();

            var affectedRows = await connection.ExecuteAsync(
                ProductQueries.Delete,
                new
                {
                    TenantId = tenantId,
                    ProductId = productId,
                    RowVersion = rowVersion
                });

            return affectedRows > 0;
        }

        #endregion
    }
}
