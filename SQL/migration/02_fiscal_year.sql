USE [KSVJClone];
GO
/* ==========================================================================
   STEP 02 - fiscal years      old company 12  ->  new company 1
   FiscalYearId numbers are kept (21, 31, 36, 37, 38, 39), so every later table keeps its fiscal year link.
   Source database name: [KSVJ]   (replace if the server uses another name)

   Earlier fiscal year: the old data has vouchers dated before the first fiscal year (2 transactions of voucher 109363
   are dated 2020-01-03, the first year 2020-2021 starts 2020-07-01). So that they belong to a fiscal year, the missing
   earlier year(s) are added here (2019-2020, not active, no opening balances). These added years are NOT in the
   FiscalYear_IdMap table (they do not exist in the old database).
   ========================================================================== */
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Old int = 12, @New int = 1;

IF NOT EXISTS (SELECT 1 FROM dbo.Migration_Log WHERE Step = '01_prepare')
BEGIN RAISERROR('Run step 01 first.', 16, 1); RETURN; END
IF EXISTS (SELECT 1 FROM dbo.Migration_Log WHERE Step = '02_fiscal_year')
BEGIN RAISERROR('Step 02 already ran (see Migration_Log).', 16, 1); RETURN; END
IF EXISTS (SELECT 1 FROM dbo.FiscalYear WHERE CompanyID = CAST(@New AS varchar(50)))
BEGIN RAISERROR('FiscalYear already has rows for company 1 - nothing copied.', 16, 1); RETURN; END

DECLARE @src int = (SELECT COUNT(*) FROM [KSVJ].dbo.FiscalYear WHERE CompanyID = CAST(@Old AS varchar(50)));
DECLARE @dst int, @added int = 0;
DECLARE @minDate datetime, @firstStart datetime, @s datetime, @e datetime;

IF @src = 0
BEGIN RAISERROR('No fiscal years found for company 12 in the old database.', 16, 1); RETURN; END

-- the earliest date used by the old vouchers / transactions
SELECT @minDate = MIN(d) FROM
(
    SELECT MIN(v.VoucherDate)       AS d FROM [KSVJ].dbo.VoucherEMaster v      WHERE v.CompanyId = @Old
    UNION ALL
    SELECT MIN(t.TransactionDate)   AS d FROM [KSVJ].dbo.Account_Transaction t WHERE t.CompanyId = @Old
) x;

BEGIN TRY
    BEGIN TRAN;

    SET IDENTITY_INSERT dbo.FiscalYear ON;

    INSERT INTO dbo.FiscalYear (FiscalYearId, CompanyID, YearName, StartDate, EndDate, Active, Preview, LastUpdateUser, LastUpdateDate)
    SELECT f.FiscalYearId, CAST(@New AS varchar(50)), f.YearName, f.StartDate, f.EndDate, f.Active, f.Preview, f.LastUpdateUser, f.LastUpdateDate
    FROM [KSVJ].dbo.FiscalYear f
    WHERE f.CompanyID = CAST(@Old AS varchar(50))
    ORDER BY f.StartDate;

    SET IDENTITY_INSERT dbo.FiscalYear OFF;

    -- cross reference of the copied years (before any year is added)
    INSERT INTO dbo.FiscalYear_IdMap (OldCompanyID, OldFiscalYearId, NewCompanyID, NewFiscalYearId, YearName)
    SELECT @Old, f.FiscalYearId, @New, f.FiscalYearId, f.YearName
    FROM dbo.FiscalYear f
    WHERE f.CompanyID = CAST(@New AS varchar(50));

    -- add earlier fiscal years (July - June) until the earliest voucher date is covered
    SELECT @firstStart = MIN(StartDate) FROM dbo.FiscalYear WHERE CompanyID = CAST(@New AS varchar(50));

    WHILE @minDate IS NOT NULL AND @minDate < @firstStart
    BEGIN
        SET @s = DATEADD(YEAR, -1, @firstStart);
        SET @e = DATEADD(DAY, -1, @firstStart);

        INSERT INTO dbo.FiscalYear (CompanyID, YearName, StartDate, EndDate, Active, Preview, LastUpdateUser, LastUpdateDate)
        VALUES (CAST(@New AS varchar(50)), CONCAT(YEAR(@s), '-', YEAR(@e)), @s, @e, 0, 0, 'migration', GETDATE());

        SET @firstStart = @s;
        SET @added = @added + 1;
    END

    SELECT @dst = COUNT(*) FROM dbo.FiscalYear WHERE CompanyID = CAST(@New AS varchar(50));

    IF @dst <> @src + @added
        RAISERROR('Row count mismatch: %d fiscal years found, %d expected. Rolled back.', 16, 1, @dst, @src);

    INSERT INTO dbo.Migration_Log (Step, RowsCopied, Note)
    VALUES ('02_fiscal_year', @dst, CONCAT('copied ', @src, ' (ids kept), added earlier years: ', @added));
    COMMIT TRAN;
    PRINT CONCAT('Step 02 done: ', @src, ' fiscal years copied, ', @added, ' earlier year(s) added.');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRAN;
    DECLARE @Err nvarchar(2000) = ERROR_MESSAGE();
    THROW 50002, @Err, 1;
END CATCH
GO

SELECT FiscalYearId, CompanyID, YearName, StartDate, EndDate, Active,
       CASE WHEN EXISTS (SELECT 1 FROM dbo.FiscalYear_IdMap m WHERE m.NewFiscalYearId = f.FiscalYearId AND m.NewCompanyID = 1)
            THEN 'copied from KSVJ' ELSE 'added by the migration' END AS Origin
FROM dbo.FiscalYear f
WHERE CompanyID = '1'
ORDER BY StartDate;
GO
