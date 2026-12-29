USE [KSVJClone];
GO
/* ==========================================================================
   STEP 04 - opening balances per fiscal year (FiscalYearOB)      old company 12 -> new company 1
   Source database name: [KSVJ]   (replace if the server uses another name)
   AccountID  = the NEW account id (what the application uses)
   PreviousAccountID (new column) = the previous account id
   Row ids (ID) and FiscalYearId are kept.
   Rows of fiscal years that are not in the FiscalYear table (old ids 0 and 20: only debit 0 / credit 0 placeholders)
   are skipped; the step stops if such a row carries an amount.
   ========================================================================== */
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Old int = 12, @New int = 1;

IF NOT EXISTS (SELECT 1 FROM dbo.Migration_Log WHERE Step = '03_chart_of_accounts')
BEGIN RAISERROR('Run step 03 first.', 16, 1); RETURN; END
IF EXISTS (SELECT 1 FROM dbo.Migration_Log WHERE Step = '04_opening_balances')
BEGIN RAISERROR('Step 04 already ran (see Migration_Log).', 16, 1); RETURN; END
IF EXISTS (SELECT 1 FROM dbo.FiscalYearOB WHERE CompanyID = @New)
BEGIN RAISERROR('FiscalYearOB already has rows for company 1 - nothing copied.', 16, 1); RETURN; END

-- the old opening balance rows whose fiscal year was copied in step 02
IF OBJECT_ID('tempdb..#ob') IS NOT NULL DROP TABLE #ob;

SELECT o.*
INTO #ob
FROM [KSVJ].dbo.FiscalYearOB o
WHERE o.CompanyID = @Old
  AND EXISTS (SELECT 1 FROM dbo.FiscalYear f WHERE f.FiscalYearId = o.FiscalYearId AND f.CompanyID = CAST(@New AS varchar(50)));

-- rows of other fiscal years: must be placeholders without an amount
IF EXISTS (SELECT 1 FROM [KSVJ].dbo.FiscalYearOB o
           WHERE o.CompanyID = @Old
             AND (ISNULL(o.Debit, 0) <> 0 OR ISNULL(o.Credit, 0) <> 0)
             AND NOT EXISTS (SELECT 1 FROM #ob c WHERE c.ID = o.ID))
BEGIN
    SELECT o.FiscalYearId, COUNT(*) AS RowsWithAmount
    FROM [KSVJ].dbo.FiscalYearOB o
    WHERE o.CompanyID = @Old
      AND (ISNULL(o.Debit, 0) <> 0 OR ISNULL(o.Credit, 0) <> 0)
      AND NOT EXISTS (SELECT 1 FROM #ob c WHERE c.ID = o.ID)
    GROUP BY o.FiscalYearId;
    RAISERROR('Opening balance rows WITH AMOUNTS refer to a fiscal year that was not copied (listed above). Stopped.', 16, 1); RETURN;
END

DECLARE @skipped int = (SELECT COUNT(*) FROM [KSVJ].dbo.FiscalYearOB WHERE CompanyID = @Old) - (SELECT COUNT(*) FROM #ob);
DECLARE @src int = (SELECT COUNT(*) FROM #ob);
DECLARE @dst int;
DECLARE @srcDr numeric(20,2) = (SELECT ISNULL(SUM(Debit), 0)  FROM #ob);
DECLARE @srcCr numeric(20,2) = (SELECT ISNULL(SUM(Credit), 0) FROM #ob);

BEGIN TRY
    BEGIN TRAN;

    SET IDENTITY_INSERT dbo.FiscalYearOB ON;

    INSERT INTO dbo.FiscalYearOB (ID, CompanyID, FiscalYearId, AccountID, Locked, Nature, Debit, Credit, ExchangeRate, PreviousAccountID)
    SELECT o.ID, @New, o.FiscalYearId, m.NewAccountID, o.Locked, o.Nature, o.Debit, o.Credit, NULL, o.AccountID
    FROM #ob o
    JOIN dbo.Account_IdMap m
      ON m.OldCompanyID = @Old AND m.OldAccountID = o.AccountID COLLATE DATABASE_DEFAULT;

    SET IDENTITY_INSERT dbo.FiscalYearOB OFF;

    SELECT @dst = COUNT(*) FROM dbo.FiscalYearOB WHERE CompanyID = @New;

    IF @dst <> @src
        RAISERROR('Row count mismatch: %d of %d opening balance rows. Rolled back.', 16, 1, @dst, @src);

    IF (SELECT ISNULL(SUM(Debit), 0) FROM dbo.FiscalYearOB WHERE CompanyID = @New) <> @srcDr
       OR (SELECT ISNULL(SUM(Credit), 0) FROM dbo.FiscalYearOB WHERE CompanyID = @New) <> @srcCr
        RAISERROR('Opening balance totals do not match the old database. Rolled back.', 16, 1);

    INSERT INTO dbo.Migration_Log (Step, RowsCopied, Note)
    VALUES ('04_opening_balances', @dst, CONCAT('debit ', @srcDr, ' credit ', @srcCr, '; skipped zero rows of unknown fiscal years: ', @skipped));
    COMMIT TRAN;
    PRINT CONCAT('Step 04 done: ', @dst, ' opening balance rows. Debit ', @srcDr, ', Credit ', @srcCr, '. Skipped ', @skipped, ' zero placeholder rows of fiscal years 0 / 20.');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRAN;
    DECLARE @Err nvarchar(2000) = ERROR_MESSAGE();
    THROW 50004, @Err, 1;
END CATCH
GO
