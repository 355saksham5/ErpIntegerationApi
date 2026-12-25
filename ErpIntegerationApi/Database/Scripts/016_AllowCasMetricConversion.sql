SET XACT_ABORT ON;

BEGIN TRY
BEGIN TRANSACTION;

    IF OBJECT_ID(
        'dbo.ProductUnitConversions',
        'U'
    ) IS NULL
BEGIN
        THROW 50001,
            'ProductUnitConversions table does not exist.',
            1;
END;

    IF EXISTS
    (
        SELECT 1
        FROM sys.check_constraints
        WHERE name = 'CK_ProductUnitConversions_Metrics'
          AND parent_object_id =
              OBJECT_ID('dbo.ProductUnitConversions')
    )
BEGIN
ALTER TABLE dbo.ProductUnitConversions
DROP CONSTRAINT CK_ProductUnitConversions_Metrics;
END;

ALTER TABLE dbo.ProductUnitConversions
    ADD CONSTRAINT CK_ProductUnitConversions_Metrics
        CHECK
            (
            FromMetric BETWEEN 0 AND 10
                AND ToMetric BETWEEN 0 AND 10
            );

COMMIT TRANSACTION;
END TRY
BEGIN CATCH
IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
