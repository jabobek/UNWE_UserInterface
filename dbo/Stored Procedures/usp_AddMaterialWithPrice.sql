
/* =====================================================================
   3. Add a New Material + Initial Price (auto-generates MATERIAL_ID)
   ===================================================================== */
CREATE   PROCEDURE dbo.usp_AddMaterialWithPrice
    @MaterialName        VARCHAR(50),
    @MaterialDescription VARCHAR(400) = NULL,
    @MaterialMeasure     VARCHAR(20) = NULL,
    @MaterialDensity     NUMERIC(10, 4) = NULL,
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

        INSERT INTO dbo.MATERIALS (MATERIAL_NAME, MATERIAL_DESCRIPTION, MATERIAL_MEASURE, MATERIAL_DENSITY)
        VALUES (@MaterialName, @MaterialDescription, @MaterialMeasure, @MaterialDensity);

        SET @NewMaterialID = SCOPE_IDENTITY();

        INSERT INTO dbo.PRICE_LIST (MATERIAL_ID, PRICE_DATE, PRICE_PRICE)
        VALUES (@NewMaterialID, @PriceDate, @InitialPrice);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
