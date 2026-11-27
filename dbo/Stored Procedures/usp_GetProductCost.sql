
/* =====================================================================
   1. Calculate Full Production Cost for a Product (as of a given date)
   - Resolves the latest material price on or before @AsOfDate
   - Sums material costs (BOM_QTY * PRICE_PRICE) and OTHER_EXPENCES
   ===================================================================== */
CREATE   PROCEDURE dbo.usp_GetProductCost
    @ProductID NUMERIC,
    @AsOfDate  DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @AsOfDate IS NULL
        SET @AsOfDate = CAST(GETDATE() AS DATE);

    -- Breakdown 1: Material Costs
    SELECT 
        p.PRODUCT_ID,
        p.PRODUCT_NAME,
        m.MATERIAL_ID,
        m.MATERIAL_NAME,
        m.MATERIAL_MEASURE,
        b.BOM_QTY,
        latest_price.PRICE_PRICE AS UNIT_PRICE,
        latest_price.PRICE_DATE  AS EFFECTIVE_PRICE_DATE,
        CAST(b.BOM_QTY * ISNULL(latest_price.PRICE_PRICE, 0) AS NUMERIC(12, 2)) AS LINE_MATERIAL_COST
    FROM dbo.PRODUCT p
    JOIN dbo.BOM b ON p.PRODUCT_ID = b.PRODUCT_ID
    JOIN dbo.MATERIALS m ON b.MATERIAL_ID = m.MATERIAL_ID
    OUTER APPLY (
        SELECT TOP 1 pl.PRICE_PRICE, pl.PRICE_DATE
        FROM dbo.PRICE_LIST pl
        WHERE pl.MATERIAL_ID = b.MATERIAL_ID
          AND pl.PRICE_DATE <= @AsOfDate
        ORDER BY pl.PRICE_DATE DESC, pl.PRICE_PRICE DESC
    ) latest_price
    WHERE p.PRODUCT_ID = @ProductID;

    -- Breakdown 2: Other Expenses
    SELECT 
        e.EXPENCE_ID,
        e.EXPENCE_NAME,
        oe.EXPRENCE_VALUE
    FROM dbo.OTHER_EXPENCES oe
    JOIN dbo.EXPENCES e ON oe.EXPENCE_ID = e.EXPENCE_ID
    WHERE oe.PRODUCT_ID = @ProductID;

    -- Summary: Total Cost (Materials + Other Expenses)
    SELECT 
        p.PRODUCT_ID,
        p.PRODUCT_NAME,
        @AsOfDate AS CALCULATION_DATE,
        ISNULL(mat.TOTAL_MATERIAL_COST, 0.00) AS TOTAL_MATERIAL_COST,
        ISNULL(exp.TOTAL_OTHER_EXPENSES, 0.00) AS TOTAL_OTHER_EXPENSES,
        CAST(ISNULL(mat.TOTAL_MATERIAL_COST, 0.00) + ISNULL(exp.TOTAL_OTHER_EXPENSES, 0.00) AS NUMERIC(12, 2)) AS GRAND_TOTAL_COST
    FROM dbo.PRODUCT p
    OUTER APPLY (
        SELECT SUM(b.BOM_QTY * lp.PRICE_PRICE) AS TOTAL_MATERIAL_COST
        FROM dbo.BOM b
        CROSS APPLY (
            SELECT TOP 1 pl.PRICE_PRICE
            FROM dbo.PRICE_LIST pl
            WHERE pl.MATERIAL_ID = b.MATERIAL_ID
              AND pl.PRICE_DATE <= @AsOfDate
            ORDER BY pl.PRICE_DATE DESC, pl.PRICE_PRICE DESC
        ) lp
        WHERE b.PRODUCT_ID = p.PRODUCT_ID
    ) mat
    OUTER APPLY (
        SELECT SUM(oe.EXPRENCE_VALUE) AS TOTAL_OTHER_EXPENSES
        FROM dbo.OTHER_EXPENCES oe
        WHERE oe.PRODUCT_ID = p.PRODUCT_ID
    ) exp
    WHERE p.PRODUCT_ID = @ProductID;
END;
