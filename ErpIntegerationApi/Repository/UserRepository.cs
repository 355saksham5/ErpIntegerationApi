using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;

namespace ErpIntegerationApi.Repository;

internal sealed class UserRepository : IUserRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public UserRepository(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager
            ?? throw new ArgumentNullException(nameof(connectionManager));
    }

    public async Task<User?> GetByMobNoAsync(
        string mobNo,
        CancellationToken? cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(mobNo))
        {
            throw new ArgumentException("Mobile number is required.", nameof(mobNo));
        }

        var token = cancellationToken ?? CancellationToken.None;
        var connection = await _connectionManager.GetConnectionAsync(token);

        return await connection.QuerySingleOrDefaultAsync<User>(
            new CommandDefinition(
                UserQueries.GetByMobNo,
                new { MobNo = mobNo },
                cancellationToken: token));
    }

    public async Task<User> GetOrCreateAsync(
        User user,
        CancellationToken? cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(user);

        var token = cancellationToken ?? CancellationToken.None;
        var connection = await _connectionManager.GetConnectionAsync(token);

        return await connection.QuerySingleAsync<User>(
            new CommandDefinition(
                UserQueries.GetOrCreate,
                new
                {
                    user.MobNo,
                    user.Name,
                    user.Location
                },
                cancellationToken: token));
    }

    public async Task<bool> UpdateNameAsync(
        string mobNo,
        string name,
        CancellationToken? cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(mobNo))
        {
            throw new ArgumentException("Mobile number is required.", nameof(mobNo));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Name is required.", nameof(name));
        }

        var token = cancellationToken ?? CancellationToken.None;
        var connection = await _connectionManager.GetConnectionAsync(token);

        var affectedRows = await connection.ExecuteAsync(
            new CommandDefinition(
                UserQueries.UpdateName,
                new
                {
                    MobNo = mobNo,
                    Name = name
                },
                cancellationToken: token));

        return affectedRows > 0;
    }

    public async Task<bool> DeleteAsync(
        string mobNo,
        CancellationToken? cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(mobNo))
        {
            throw new ArgumentException("Mobile number is required.", nameof(mobNo));
        }

        var token = cancellationToken ?? CancellationToken.None;
        var connection = await _connectionManager.GetConnectionAsync(token);

        var affectedRows = await connection.ExecuteAsync(
            new CommandDefinition(
                UserQueries.Delete,
                new { MobNo = mobNo },
                cancellationToken: token));

        return affectedRows > 0;
    }
}
