using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;

namespace ErpIntegerationApi.Business;

public interface IUserService
{
    Task<User?> GetUserByMobNoAsync(string mobNo, CancellationToken? cancellationToken);

    Task<User> CreateUserAsync(UserRequestDto request, CancellationToken? cancellationToken);

    Task<bool> UpdateUserAsync(string mobNo, string name, CancellationToken? cancellationToken);

    Task<bool> DeactivateUserAsync(string mobNo, CancellationToken? cancellationToken);
}