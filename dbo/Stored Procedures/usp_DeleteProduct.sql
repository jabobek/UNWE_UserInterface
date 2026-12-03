
/* =====================================================================
   6. Delete a Product Safely (cleans up child rows first)
   ===================================================================== */
CREATE   PROCEDURE dbo.usp_DeleteProduct
    @ProductID NUMERIC
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE dbo.MODELS_3D
        SET LINKED_PRODUCT_ID = NULL
        WHERE LINKED_PRODUCT_ID = @ProductID;

        DELETE FROM dbo.BOM WHERE PRODUCT_ID = @ProductID;
        DELETE FROM dbo.OTHER_EXPENCES WHERE PRODUCT_ID = @ProductID;
        DELETE FROM dbo.PRODUCT WHERE PRODUCT_ID = @ProductID;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END;
