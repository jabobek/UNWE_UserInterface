
/* =====================================================================
   3. Add a New Material + Initial Price (auto-generates MATERIAL_ID)
   ===================================================================== */
CREATE   PROCEDURE dbo.usp_AddMaterialWithPrice
    @MaterialName        VARCHAR(50),
    @MaterialDescription VARCHAR(400) = NULL,
    @MaterialMeasure     VARCHAR(20) = NULL,
    @InitialPrice        NUMERIC(10, 2),
    @PriceDate           DATE = NULL,
    @NewMaterialID       NUMERIC OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        IF EXISTS (SELECT 1 FROM dbo.MATERIALS WHERE MATERIAL_NAME = @MaterialName)
        BEGIN
            RAISERROR('A material with this name already exists.', 16, 1);
        END

        IF @PriceDate IS NULL
            SET @PriceDate = CAST(GETDATE() AS DATE);

        SELECT @NewMaterialID = ISNULL(MAX(MATERIAL_ID), 100) + 1 FROM dbo.MATERIALS;

        INSERT INTO dbo.MATERIALS (MATERIAL_ID, MATERIAL_NAME, MATERIAL_DESCRIPTION, MATERIAL_MEASURE)
        VALUES (@NewMaterialID, @MaterialName, @MaterialDescription, @MaterialMeasure);

        INSERT INTO dbo.PRICE_LIST (MATERIAL_ID, PRICE_DATE, PRICE_PRICE)
        VALUES (@NewMaterialID, @PriceDate, @InitialPrice);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
