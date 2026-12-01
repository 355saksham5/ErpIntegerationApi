namespace ErpIntegerationApi.Infrastructure.Database.SqlQueries;

internal static class UserQueries
{
    public const string GetByMobNo = @"
            SELECT
                MobNo,
                Name,
                Location
            FROM dbo.Users
            WHERE MobNo = @MobNo;";

    public const string GetOrCreate = @"
            IF NOT EXISTS
            (
                SELECT 1
                FROM dbo.Users WITH (UPDLOCK, HOLDLOCK)
                WHERE MobNo = @MobNo
            )
            BEGIN
                INSERT INTO dbo.Users
                (
                    MobNo,
                    Name,
                    Location
                )
                VALUES
                (
                    @MobNo,
                    @Name,
                    @Location
                );
            END;

            SELECT
                MobNo,
                Name,
                Location
            FROM dbo.Users
            WHERE MobNo = @MobNo;";

    public const string UpdateName = @"
            UPDATE dbo.Users
            SET Name = @Name
            WHERE MobNo = @MobNo;";

    public const string Delete = @"
            DELETE FROM dbo.Users
            WHERE MobNo = @MobNo
              AND NOT EXISTS
              (
                  SELECT 1
                  FROM dbo.TenantUsers
                  WHERE UserId = @MobNo
              );";
}