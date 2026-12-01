using ErpIntegerationApi.Models.External;

namespace ErpIntegerationApi.Repository;

internal interface IUserRepository
{
    Task<User?> GetByMobNoAsync(string mobNo);

    Task<User> GetOrCreateAsync(User user);

    Task<bool> UpdateNameAsync(string mobNo, string name);

    Task<bool> DeleteAsync(string mobNo);
}