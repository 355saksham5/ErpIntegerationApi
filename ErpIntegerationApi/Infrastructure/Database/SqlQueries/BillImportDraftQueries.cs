namespace ErpIntegerationApi.Infrastructure.Database.SqlQueries;

internal static class BillImportDraftQueries
{
    public const string Create = @"
        INSERT INTO dbo.BillImportDrafts
        (
            ImportDraftId,
            TenantId,
            TenantUserId,
            OriginalFileName,
            ContentType,
            ExtractionJson,
            MatchingJson,
            PreviewJson,
            Status,
            ExpiresAt
        )
        OUTPUT
            INSERTED.ImportDraftId,
            INSERTED.CreatedAt,
            INSERTED.RowVersion
        VALUES
        (
            @ImportDraftId,
            @TenantId,
            @TenantUserId,
            @OriginalFileName,
            @ContentType,
            @ExtractionJson,
            @MatchingJson,
            @PreviewJson,
            @Status,
            @ExpiresAt
        );";

    public const string GetById = @"
        SELECT
            ImportDraftId,
            TenantId,
            TenantUserId,
            OriginalFileName,
            ContentType,
            ExtractionJson,
            MatchingJson,
            PreviewJson,
            Status,
            CreatedAt,
            ExpiresAt,
            ConfirmedAt,
            RowVersion
        FROM dbo.BillImportDrafts
        WHERE TenantId = @TenantId
          AND ImportDraftId = @ImportDraftId;";

    public const string Update = @"
        UPDATE dbo.BillImportDrafts
        SET
            ExtractionJson = @ExtractionJson,
            MatchingJson = @MatchingJson,
            PreviewJson = @PreviewJson
        OUTPUT INSERTED.RowVersion
        WHERE TenantId = @TenantId
          AND ImportDraftId = @ImportDraftId
          AND Status = 0
          AND ExpiresAt > SYSUTCDATETIME()
          AND RowVersion = @RowVersion;";

    public const string UpdateStatus = @"
        UPDATE dbo.BillImportDrafts
        SET
            Status = @Status,
            ConfirmedAt = @ConfirmedAt
        WHERE TenantId = @TenantId
          AND ImportDraftId = @ImportDraftId
          AND Status = 0
          AND ExpiresAt > SYSUTCDATETIME();";
}
