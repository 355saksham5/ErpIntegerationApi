using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;

namespace ErpIntegerationApi.Repository;

internal class UserRepository : IUserRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public UserRepository(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager;
    }

    public async Task<User?> GetByMobNoAsync(string mobNo, CancellationToken? cancellationToken)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QuerySingleOrDefaultAsync<User>(
            UserQueries.GetByMobNo,
            new { MobNo = mobNo });
    }

    public async Task<User> GetOrCreateAsync(User user, CancellationToken? cancellationToken)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        return await connection.QuerySingleAsync<User>(
            UserQueries.GetOrCreate,
            new
            {
                user.MobNo,
                user.Name,
                user.Location
            });
    }

    public async Task<bool> UpdateNameAsync(string mobNo, string name, CancellationToken? cancellationToken)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        var affectedRows = await connection.ExecuteAsync(
            UserQueries.UpdateName,
            new
            {
                MobNo = mobNo,
                Name = name
            });

        return affectedRows > 0;
    }

    public async Task<bool> DeleteAsync(string mobNo, CancellationToken? cancellationToken)
    {
        var connection = await _connectionManager.GetConnectionAsync();

        var affectedRows = await connection.ExecuteAsync(
            UserQueries.Delete,
            new { MobNo = mobNo });

        return affectedRows > 0;
    }
}