using Dapper;
using ErpIntegerationApi.Infrastructure.Database;
using ErpIntegerationApi.Infrastructure.Database.SqlQueries;
using ErpIntegerationApi.Models.External;
using ErpIntegerationApi.Models.Internal;
using System.Data;
using System.Data.Common;

namespace ErpIntegerationApi.Repository;

internal sealed class TenantUserRepository : ITenantUserRepository
{
    private readonly IDbConnectionManager _connectionManager;

    public TenantUserRepository(IDbConnectionManager connectionManager)
    {
        _connectionManager = connectionManager
            ?? throw new ArgumentNullException(nameof(connectionManager));
    }

    public async Task<PagedResponse<TenantUser>> GetAllUsersOfTenantAsync(
        Guid tenantId,
        int page,
        int pageSize,
        CancellationToken? cancellationToken)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("Tenant ID is required.", nameof(tenantId));
        }

        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page), "Page must be greater than zero.");
        }

        if (pageSize < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be greater than zero.");
        }

        var token = cancellationToken ?? CancellationToken.None;
        var connection = await _connectionManager.GetConnectionAsync(token);
        var offset = (long)(page - 1) * pageSize;

        var command = new CommandDefinition(
            TenantUserQueries.GetAll,
            new
            {
                TenantId = tenantId,
                Offset = offset,
                PageSize = pageSize
            },
            cancellationToken: token);

        await using var result = await connection.QueryMultipleAsync(command);

        var totalCount = await result.ReadSingleAsync<long>();
        var users = await result.ReadAsync<TenantUser>();

        return new PagedResponse<TenantUser>
        {
            Items = users,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = (long)Math.Ceiling((double)totalCount / pageSize)
        };
    }

    public async Task<TenantUser?> GetEntityByIdAsync(
        Guid tenantId,
        Guid id,
        IDbTransaction? transaction = null)
    {
        var connection = await GetConnectionAsync(transaction);

        return await connection.QuerySingleOrDefaultAsync<TenantUser>(
            TenantUserQueries.GetById,
            new
            {
                TenantId = tenantId,
                Id = id
            },
            transaction: transaction);
    }

    public async Task<TenantUser?> GetByUserAsync(
        Guid tenantId,
        string userId,
        IDbTransaction? transaction = null)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("User ID is required.", nameof(userId));
        }

        var connection = await GetConnectionAsync(transaction);

        return await connection.QuerySingleOrDefaultAsync<TenantUser>(
            TenantUserQueries.GetByUser,
            new
            {
                TenantId = tenantId,
                UserId = userId
            },
            transaction: transaction);
    }

    public async Task<TenantUser> CreateAsync(
        TenantUser tenantUser,
        IDbTransaction? transaction = null,
        CancellationToken? cancellationToken = null)
    {
        ArgumentNullException.ThrowIfNull(tenantUser);

        var token = cancellationToken ?? CancellationToken.None;
        var connection = await GetConnectionAsync(transaction, token);

        var generatedValues = await connection.QuerySingleAsync<TenantUser>(
            new CommandDefinition(
                TenantUserQueries.Create,
                tenantUser,
                transaction: transaction,
                cancellationToken: token));

        tenantUser.Id = generatedValues.Id;
        tenantUser.RowVersion = generatedValues.RowVersion;

        return tenantUser;
    }

    public async Task<byte[]?> UpdateAsync(
        TenantUser tenantUser,
        IDbTransaction? transaction = null,
        CancellationToken? cancellationToken = null)
    {
        ArgumentNullException.ThrowIfNull(tenantUser);

        var token = cancellationToken ?? CancellationToken.None;
        var connection = await GetConnectionAsync(transaction, token);

        return await connection.QuerySingleOrDefaultAsync<byte[]>(
            new CommandDefinition(
                TenantUserQueries.Update,
                tenantUser,
                transaction: transaction,
                cancellationToken: token));
    }

    public async Task<bool> DeleteAsync(
        Guid tenantId,
        string mobNo,
        byte[] rowVersion,
        IDbTransaction? transaction = null,
        CancellationToken? cancellationToken = null)
    {
        if (string.IsNullOrWhiteSpace(mobNo))
        {
            throw new ArgumentException("User ID is required.", nameof(mobNo));
        }

        ArgumentNullException.ThrowIfNull(rowVersion);

        var token = cancellationToken ?? CancellationToken.None;
        var connection = await GetConnectionAsync(transaction, token);

        var affectedRows = await connection.ExecuteAsync(
            new CommandDefinition(
                TenantUserQueries.Delete,
                new
                {
                    TenantId = tenantId,
                    UserId = mobNo,
                    RowVersion = rowVersion
                },
                transaction: transaction,
                cancellationToken: token));

        return affectedRows > 0;
    }

    private async Task<DbConnection> GetConnectionAsync(
        IDbTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (transaction is null)
        {
            return await _connectionManager.GetConnectionAsync(cancellationToken);
        }

        if (transaction.Connection is not DbConnection connection)
        {
            throw new InvalidOperationException(
                "The supplied transaction is not associated with an active database connection.");
        }

        if (connection.State != ConnectionState.Open)
        {
            throw new InvalidOperationException(
                "The connection associated with the supplied transaction is not open.");
        }

        return connection;
    }
}
