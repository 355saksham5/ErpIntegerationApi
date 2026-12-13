using ErpIntegerationApi.Models.Dtos;
using ErpIntegerationApi.Models.External;
using ErpIntegerationApi.Repository;
using static ErpIntegerationApi.Helpers.Constants;

namespace ErpIntegerationApi.Business;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly ILogger<UserService> _logger;

    public UserService(IUserRepository userRepository, ILogger<UserService> logger)
    {
        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task<User?> GetUserByMobNoAsync(string mobNo, CancellationToken? cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(mobNo))
            throw new ArgumentException("Mobile number is required.");

        _logger.LogInformation("Fetching user by mobile number.");

        var user = await _userRepository.GetByMobNoAsync(mobNo, cancellationToken);

        if (user == null)
        {
            _logger.LogWarning("User was not found.");
            return null;
        }

        return user;
    }

    public async Task<User> CreateUserAsync(UserRequestDto request, CancellationToken? cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        _logger.LogInformation("Creating a new user.");

        var createdUser = await _userRepository.GetOrCreateAsync(MapToUser(request), cancellationToken);

        _logger.LogInformation("User created successfully.");

        return createdUser;
    }

    public async Task<bool> UpdateUserAsync(string mobNo, string name, CancellationToken? cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(mobNo))
            throw new ArgumentException("Mobile number is required.");

        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name is required.");

        _logger.LogInformation("Updating user details.");

        var isSuccess = await _userRepository.UpdateNameAsync(mobNo, name, cancellationToken);

        _logger.LogInformation("User updated successfully.");

        return isSuccess;
    }

    public async Task<bool> DeactivateUserAsync(string mobNo, CancellationToken? cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(mobNo))
            throw new ArgumentException("Mobile number is required.");

        _logger.LogInformation("Deactivating user.");

        var result = await _userRepository.DeleteAsync(mobNo, cancellationToken);

        if (result) _logger.LogInformation("User deleted successfully.");

        return result;
    }

    #region Private Methods

    private static User MapToUser(UserRequestDto request)
    {
        return new User
        {
            Name = request.Name,
            MobNo = request.MobNo,
            Location = request.Location ?? DefaultLocation
        };
    }

    #endregion
}