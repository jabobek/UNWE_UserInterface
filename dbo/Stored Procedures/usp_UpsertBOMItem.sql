
/* =====================================================================
   4. Add or Update a Material Line in a Product's BOM (Upsert)
   ===================================================================== */
CREATE   PROCEDURE dbo.usp_UpsertBOMItem
    @ProductID  NUMERIC,
    @MaterialID NUMERIC,
    @Quantity   NUMERIC(10, 3)
AS
BEGIN
    SET NOCOUNT ON;

    IF @Quantity <= 0
    BEGIN
        DELETE FROM dbo.BOM
        WHERE PRODUCT_ID = @ProductID AND MATERIAL_ID = @MaterialID;
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM dbo.BOM WHERE PRODUCT_ID = @ProductID AND MATERIAL_ID = @MaterialID)
    BEGIN
        UPDATE dbo.BOM
        SET BOM_QTY = @Quantity
        WHERE PRODUCT_ID = @ProductID AND MATERIAL_ID = @MaterialID;
    END
    ELSE
    BEGIN
        INSERT INTO dbo.BOM (PRODUCT_ID, MATERIAL_ID, BOM_QTY)
        VALUES (@ProductID, @MaterialID, @Quantity);
    END
END;
