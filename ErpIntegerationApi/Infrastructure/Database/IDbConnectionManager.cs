using System.Data.Common;

namespace ErpIntegerationApi.Infrastructure.Database
{
    public interface IDbConnectionManager
    {
        Task<DbConnection> GetConnectionAsync();
    }
}
