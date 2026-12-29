/* ==========================================================================
   Fiscal Year OBs screen (Admin/FiscalYearOBs.aspx) with the opening balances of EVERY fiscal year
   Run once on the website database (select it in the toolbar first). Safe to run again.

   The screen was written for one set of opening balances. The migrated data has one set per fiscal year
   (FiscalYearOB.FiscalYearId), so:
     - FiscalYearOB_sel        lists only the fiscal year chosen on the screen (new parameter @FiscalYearId) and creates the
                               missing rows of THAT year only
     - FiscalYearOB_Ins_Accounts  new optional @FiscalYearId: adds the accounts that have no row in that year (with the year id)
                               (without @FiscalYearId it works as before: only accounts with no opening balance row at all);
                               a CLOSED year (not marked Active) gets no new rows
     - FiscalYearOB_upd        refuses to change the opening balance of a closed fiscal year
     - dbo.fnFiscalYearIsOpen  open = marked Active (if no year is Active, the newest year is open)
     - FiscalYearOB_zero_upd   new optional @FiscalYearId; it now also stays inside the company (before it zeroed every row of
                               every company and year)
   The grid column "GST Acc" is removed from the page (the procedure never returned it; KSVJ has no GST accounts).
   ========================================================================== */
/* safety: these procedures belong to the website database (KSVJClone), never to the old KSVJ database */
IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;      -- everything below is skipped (it is switched off again at the end)
END
GO
/* A fiscal year is OPEN when it is marked Active; every other year is CLOSED (its opening balances cannot be changed).
   If no year of the company is marked Active at all, the newest year counts as open. Rows without a year are never locked. */
IF OBJECT_ID('dbo.fnFiscalYearIsOpen') IS NULL
    EXEC ('CREATE FUNCTION dbo.fnFiscalYearIsOpen (@CompanyID varchar(50), @FiscalYearId int) RETURNS bit AS BEGIN RETURN 1 END');
GO

ALTER FUNCTION dbo.fnFiscalYearIsOpen (@CompanyID varchar(50), @FiscalYearId int)
RETURNS bit
AS
BEGIN
    DECLARE @r bit = 0;

    IF @FiscalYearId IS NULL
        RETURN 1;

    IF EXISTS (SELECT 1 FROM dbo.FiscalYear WHERE FiscalYearId = @FiscalYearId AND CompanyID = @CompanyID AND Active = 1)
        SET @r = 1;
    ELSE IF NOT EXISTS (SELECT 1 FROM dbo.FiscalYear WHERE CompanyID = @CompanyID AND Active = 1)
         AND @FiscalYearId = (SELECT TOP 1 FiscalYearId FROM dbo.FiscalYear WHERE CompanyID = @CompanyID ORDER BY StartDate DESC)
        SET @r = 1;

    RETURN @r;
END
GO
ALTER PROCEDURE [dbo].[FiscalYearOB_Ins_Accounts]
(
     @CompanyID    VARCHAR(100) = NULL
    ,@FiscalYearId VARCHAR(100) = NULL
)
AS
BEGIN
    SET @FiscalYearId = NULLIF(NULLIF(LTRIM(RTRIM(@FiscalYearId)), ''), '0');   -- blank / 0 = no fiscal year chosen
    DECLARE @FY int = CASE WHEN @FiscalYearId IS NOT NULL AND @FiscalYearId NOT LIKE '%[^0-9]%' THEN CONVERT(int, @FiscalYearId) END;

    -- Insert new accounts into FiscalYearOB (for the given fiscal year; without one: accounts that have no row at all)
    IF @FY IS NULL OR dbo.fnFiscalYearIsOpen(@CompanyID, @FY) = 1      -- a closed year gets no new rows
    INSERT INTO FiscalYearOB (CompanyID, FiscalYearId, AccountID, Locked, Debit, Credit)
    SELECT
        a.CompanyID,
        @FY,
        a.AccountID,
        Locked = CASE
                   WHEN a.IsActive = 'N' THEN '1'
                   WHEN a.IsActive = 'Y' THEN '0'
                   ELSE '-1'
                 END,
        Debit = 0,
        Credit = 0
    FROM Account_Master1 a
    LEFT JOIN FiscalYearOB b
        ON a.CompanyID = b.CompanyID
       AND a.AccountID = b.AccountID
       AND (@FY IS NULL OR b.FiscalYearId = @FY)
    WHERE a.CompanyID = @CompanyID
      AND a.IsHeadAccount = 'N'
      AND b.AccountID IS NULL;

    -- Opening balances belong to transaction accounts only: drop empty rows left for head accounts
    IF @FY IS NULL OR dbo.fnFiscalYearIsOpen(@CompanyID, @FY) = 1
    DELETE o
    FROM FiscalYearOB o
    JOIN Account_Master1 h ON h.CompanyID = o.CompanyID AND h.AccountID = o.AccountID
    WHERE o.CompanyID = @CompanyID AND h.IsHeadAccount = 'Y'
      AND ISNULL(o.Debit, 0) = 0 AND ISNULL(o.Credit, 0) = 0
      AND (@FY IS NULL OR o.FiscalYearId = @FY);

    -- Delete accounts from FiscalYearOB that are no longer in Account_Master1
    DELETE a
    FROM FiscalYearOB a
    LEFT JOIN Account_Master1 b
        ON a.CompanyID = b.CompanyID
       AND a.AccountID = b.AccountID
    WHERE a.CompanyID = @CompanyID
      AND b.AccountID IS NULL;
END
GO

ALTER PROCEDURE [dbo].[FiscalYearOB_sel]
(
     @CompanyID    VARCHAR(100) = NULL
    ,@FiscalYearId VARCHAR(100) = NULL
)
AS
BEGIN
    SET @FiscalYearId = NULLIF(NULLIF(LTRIM(RTRIM(@FiscalYearId)), ''), '0');   -- blank / 0 = no fiscal year chosen
    DECLARE @FY int = CASE WHEN @FiscalYearId IS NOT NULL AND @FiscalYearId NOT LIKE '%[^0-9]%' THEN CONVERT(int, @FiscalYearId) END;

    --// Insert new accounts into the opening balance table (of the chosen fiscal year) //
    EXEC dbo.FiscalYearOB_Ins_Accounts @CompanyID, @FiscalYearId;

    --// Select //
    SELECT  a.ID
          , a.CompanyID
          , a.FiscalYearId
          , b.Level1
          , a.AccountID
          , b.AccountTitle
          , ActiveAccount = CASE WHEN b.IsActive = 'Y' THEN 'Active Account'
                                 WHEN b.IsActive = 'N' THEN 'Inactive Account'
                                 ELSE '' END
          , Debit  = ISNULL(a.Debit, 0)
          , Credit = ISNULL(a.Credit, 0)
          , ExpHeadName = ''
    FROM FiscalYearOB a
    JOIN Account_Master1 b ON a.CompanyID = b.CompanyID AND a.AccountID = b.AccountID
    WHERE a.CompanyID = @CompanyID
      AND b.IsHeadAccount = 'N'
      AND (@FY IS NULL OR a.FiscalYearId = @FY)
    ORDER BY b.Level1 ASC, a.AccountID ASC;
END
GO

ALTER PROCEDURE [dbo].[FiscalYearOB_zero_upd]
(
     @CompanyID    VARCHAR(100) = NULL
    ,@FiscalYearId VARCHAR(100) = NULL
)
AS
BEGIN
    SET @FiscalYearId = NULLIF(NULLIF(LTRIM(RTRIM(@FiscalYearId)), ''), '0');   -- blank / 0 = no fiscal year chosen
    DECLARE @FY int = CASE WHEN @FiscalYearId IS NOT NULL AND @FiscalYearId NOT LIKE '%[^0-9]%' THEN CONVERT(int, @FiscalYearId) END;

    UPDATE a SET a.Debit = 0, a.Credit = 0
    FROM FiscalYearOB a
    WHERE (ISNULL(a.Debit, 0) > 0 OR ISNULL(a.Credit, 0) > 0)
      AND dbo.fnFiscalYearIsOpen(CONVERT(varchar(50), a.CompanyID), a.FiscalYearId) = 1      -- never in a closed year
      AND (NULLIF(@CompanyID, '') IS NULL OR a.CompanyID = @CompanyID)
      AND (@FY IS NULL OR a.FiscalYearId = @FY);
END
GO

ALTER PROCEDURE [dbo].[FiscalYearOB_upd]
(
     @ID     VARCHAR(100) = NULL
    ,@Debit  VARCHAR(100) = NULL
    ,@Credit VARCHAR(100) = NULL
)
AS
BEGIN
    -- the opening balance of a closed fiscal year cannot be changed
    IF EXISTS (SELECT 1 FROM FiscalYearOB a
               WHERE a.ID = @ID AND dbo.fnFiscalYearIsOpen(CONVERT(varchar(50), a.CompanyID), a.FiscalYearId) = 0)
    BEGIN
        RAISERROR('This fiscal year is closed: its opening balances cannot be changed.', 16, 1);
        RETURN;
    END

    UPDATE a SET a.Debit = ISNULL(@Debit, 0), a.Credit = ISNULL(@Credit, 0)
    FROM FiscalYearOB a
    WHERE a.ID = @ID;
END
GO
-- check
SELECT OBJECT_NAME(object_id) AS ProcedureName,
       CASE WHEN definition LIKE '%@FiscalYearId%' OR definition LIKE '%fnFiscalYearIsOpen%' THEN 'fiscal-year aware' ELSE 'NOT CHANGED' END AS State
FROM sys.sql_modules
WHERE object_id IN (OBJECT_ID('dbo.FiscalYearOB_Ins_Accounts'), OBJECT_ID('dbo.FiscalYearOB_sel'), OBJECT_ID('dbo.FiscalYearOB_zero_upd'), OBJECT_ID('dbo.FiscalYearOB_upd'));
GO

SET NOEXEC OFF;
GO
