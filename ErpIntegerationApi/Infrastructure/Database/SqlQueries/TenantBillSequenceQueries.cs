namespace ErpIntegerationApi.Infrastructure.Database.SqlQueries;

internal static class TenantBillSequenceQueries
{
    /// <summary>
    /// Atomically allocates the next bill sequence for a tenant.
    /// Must execute inside the billing transaction.
    /// </summary>
    public const string AllocateNext = @"
        DECLARE @Allocated TABLE
        (
            LastSequence BIGINT NOT NULL
        );

        UPDATE dbo.TenantBillSequences WITH (UPDLOCK, HOLDLOCK)
        SET
            LastSequence = LastSequence + 1,
            UpdatedAt = SYSUTCDATETIME()
        OUTPUT INSERTED.LastSequence
        INTO @Allocated (LastSequence)
        WHERE TenantId = @TenantId;

        IF NOT EXISTS (SELECT 1 FROM @Allocated)
        BEGIN
            INSERT INTO dbo.TenantBillSequences
            (
                TenantId,
                LastSequence,
                UpdatedAt
            )
            OUTPUT INSERTED.LastSequence
            INTO @Allocated (LastSequence)
            VALUES
            (
                @TenantId,
                1,
                SYSUTCDATETIME()
            );
        END;

        SELECT LastSequence
        FROM @Allocated;";
}