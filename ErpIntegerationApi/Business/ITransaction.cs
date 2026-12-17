using System.Data.Common;

namespace ErpIntegerationApi.Business
{
    public interface ITransaction
    {
        DbTransaction? CurrentTransaction { get; }
        Task BeginTransactionAsync();
        Task CommitTransactionAsync();
        Task RollbackTransactionAsync();
    }
}
