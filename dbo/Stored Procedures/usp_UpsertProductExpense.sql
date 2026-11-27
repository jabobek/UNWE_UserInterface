
/* =====================================================================
   5. Add or Update an Expense Line for a Product (Upsert)
   ===================================================================== */
CREATE   PROCEDURE dbo.usp_UpsertProductExpense
    @ProductID    NUMERIC,
    @ExpenseID    NUMERIC,
    @ExpenseValue NUMERIC(10, 2)
AS
BEGIN
    SET NOCOUNT ON;

    IF @ExpenseValue <= 0
    BEGIN
        DELETE FROM dbo.OTHER_EXPENCES
        WHERE PRODUCT_ID = @ProductID AND EXPENCE_ID = @ExpenseID;
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM dbo.OTHER_EXPENCES WHERE PRODUCT_ID = @ProductID AND EXPENCE_ID = @ExpenseID)
    BEGIN
        UPDATE dbo.OTHER_EXPENCES
        SET EXPRENCE_VALUE = @ExpenseValue
        WHERE PRODUCT_ID = @ProductID AND EXPENCE_ID = @ExpenseID;
    END
    ELSE
    BEGIN
        INSERT INTO dbo.OTHER_EXPENCES (PRODUCT_ID, EXPENCE_ID, EXPRENCE_VALUE)
        VALUES (@ProductID, @ExpenseID, @ExpenseValue);
    END
END;
