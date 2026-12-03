
/* =====================================================================
   2. Add a New Product (auto-generates next PRODUCT_ID)
   ===================================================================== */
CREATE   PROCEDURE dbo.usp_AddProduct
    @ProductName        VARCHAR(50),
    @ProductDescription VARCHAR(100) = NULL,
    @NewProductID       NUMERIC OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM dbo.PRODUCT WHERE PRODUCT_NAME = @ProductName)
    BEGIN
        RAISERROR('A product with this name already exists.', 16, 1);
        RETURN;
    END

    INSERT INTO dbo.PRODUCT (PRODUCT_NAME, PRODUCT_DESCRIPTION)
    VALUES (@ProductName, @ProductDescription);

    SET @NewProductID = SCOPE_IDENTITY();
END;
