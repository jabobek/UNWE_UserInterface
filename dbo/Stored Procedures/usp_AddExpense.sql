CREATE PROCEDURE dbo.usp_AddExpense
    @ExpenseName  VARCHAR(20),
    @NewExpenseID NUMERIC OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM dbo.EXPENCES WHERE EXPENCE_NAME = @ExpenseName)
    BEGIN
        RAISERROR('An expense with this name already exists.', 16, 1);
        RETURN;
    END

    INSERT INTO dbo.EXPENCES (EXPENCE_NAME)
    VALUES (@ExpenseName);

    SET @NewExpenseID = SCOPE_IDENTITY();
END;
