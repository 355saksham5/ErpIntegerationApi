using ErpIntegerationApi.Models.External;

namespace ErpIntegerationApi.Repository;

public interface IUserRepository
{
    Task<User?> GetByMobNoAsync(string mobNo, CancellationToken? cancellationToken);

    Task<User> GetOrCreateAsync(User user, CancellationToken? cancellationToken);

    Task<bool> UpdateNameAsync(string mobNo, string name, CancellationToken? cancellationToken);

    Task<bool> DeleteAsync(string mobNo, CancellationToken? cancellationToken);
}