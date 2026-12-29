/* KSVJ accounts migration - steps 01 to 08 in one file. Read 00_README.md first. Back up KSVJClone before running. */

/* ################################ 01_prepare ################################ */
USE [KSVJClone];
GO
/* ==========================================================================
   STEP 01 - helper tables (the "previous id  <->  new id" cross reference)
   Safe to run more than once.

   Migration_Log       what ran, when, how many rows
   Account_IdMap       one row per migrated account: old (previous) id and new id
   FiscalYear_IdMap    one row per migrated fiscal year: old id and new id (same number)
   FiscalYearOB.PreviousAccountID   new column: the previous account id of an opening balance row
   Account_Master1.TotLevel, Level1 .. Level6   computed columns: kept at the original id lengths (1, 2, 4, 7, 10 digits)
   ========================================================================== */
SET NOCOUNT ON;

IF OBJECT_ID('dbo.Migration_Log') IS NULL
    CREATE TABLE dbo.Migration_Log
    (
        LogId      int IDENTITY(1,1) CONSTRAINT PK_Migration_Log PRIMARY KEY,
        Step       varchar(60)   NOT NULL,
        RunOn      datetime      NOT NULL CONSTRAINT DF_Migration_Log_RunOn DEFAULT (GETDATE()),
        RunBy      sysname       NOT NULL CONSTRAINT DF_Migration_Log_RunBy DEFAULT (SUSER_SNAME()),
        RowsCopied int           NULL,
        Note       nvarchar(500) NULL
    );
GO

IF OBJECT_ID('dbo.Account_IdMap') IS NULL
    CREATE TABLE dbo.Account_IdMap
    (
        MapId          int IDENTITY(1,1) CONSTRAINT PK_Account_IdMap PRIMARY KEY,
        OldCompanyID   int          NOT NULL,
        NewCompanyID   int          NOT NULL,
        OldAccountID   varchar(16)  NOT NULL,      -- previous account id (1 to 10 digits)
        NewAccountID   varchar(16)  NOT NULL,      -- new account id (the same as the old id: ids are copied as they are)
        AccountTitle   varchar(80)  NULL,
        IsHeadAccount  varchar(1)   NULL,
        OldParentID    varchar(11)  NULL,
        NewParentID    varchar(11)  NULL,
        OldTotLevel    int          NULL,
        NewTotLevel    int          NULL,
        IdRule         varchar(200) NULL,          -- how the new id was produced
        MigratedOn     datetime     NOT NULL CONSTRAINT DF_Account_IdMap_On DEFAULT (GETDATE()),
        CONSTRAINT UQ_Account_IdMap_Old UNIQUE (OldCompanyID, OldAccountID),
        CONSTRAINT UQ_Account_IdMap_New UNIQUE (NewCompanyID, NewAccountID)
    );
GO

IF OBJECT_ID('dbo.FiscalYear_IdMap') IS NULL
    CREATE TABLE dbo.FiscalYear_IdMap
    (
        OldCompanyID   int          NOT NULL,
        OldFiscalYearId int         NOT NULL,
        NewCompanyID   int          NOT NULL,
        NewFiscalYearId int         NOT NULL,
        YearName       varchar(100) NULL,
        MigratedOn     datetime     NOT NULL CONSTRAINT DF_FiscalYear_IdMap_On DEFAULT (GETDATE()),
        CONSTRAINT PK_FiscalYear_IdMap PRIMARY KEY (OldCompanyID, OldFiscalYearId)
    );
GO

IF COL_LENGTH('dbo.FiscalYearOB', 'PreviousAccountID') IS NULL
    ALTER TABLE dbo.FiscalYearOB ADD PreviousAccountID varchar(16) NULL;
GO

-- Account_Master1.TotLevel and Level1..Level6 are COMPUTED columns: they work out the level from the LENGTH of AccountID
-- (1, 2, 4, 7, 10 digits - the ids are copied as they are). An earlier version of this migration changed them for longer ids;
-- they are put back to the original definition of the old database (same as [KSVJ].dbo.Account_Master1).
-- (Nothing writes to computed columns, so step 03 does not insert them.)
IF EXISTS (SELECT 1 FROM sys.computed_columns
           WHERE object_id = OBJECT_ID('dbo.Account_Master1') AND name = 'TotLevel' AND definition NOT LIKE '%(14)%')
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.Account_Master1 WHERE LEN(AccountID) NOT IN (1, 2, 4, 7, 10, 13, 14))
    BEGIN
        RAISERROR('Account_Master1 still has accounts with the longer ids of the earlier version: run 99_rollback.sql first, then this step. Nothing changed.', 16, 1);
        RETURN;
    END

    -- two indexes (step 07) carry TotLevel: drop them, they are created again below
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Master1_Parent' AND object_id = OBJECT_ID('dbo.Account_Master1'))
        DROP INDEX IX_Account_Master1_Parent ON dbo.Account_Master1;
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Master1_Head' AND object_id = OBJECT_ID('dbo.Account_Master1'))
        DROP INDEX IX_Account_Master1_Head ON dbo.Account_Master1;

    ALTER TABLE dbo.Account_Master1 DROP COLUMN Level6, Level5, Level4, Level3, Level2, Level1, TotLevel;

    ALTER TABLE dbo.Account_Master1 ADD
        TotLevel AS (CASE LEN([AccountID]) WHEN 1 THEN 1 WHEN 2 THEN 2 WHEN 4 THEN 3 WHEN 7 THEN 4 WHEN 10 THEN 5 WHEN 14 THEN 6 END),
        Level1   AS (CASE WHEN LEN([AccountID]) > 1  THEN SUBSTRING([AccountID], 1, 1)  END),
        Level2   AS (CASE WHEN LEN([AccountID]) >= 2  THEN SUBSTRING([AccountID], 1, 2)  END),
        Level3   AS (CASE WHEN LEN([AccountID]) >= 4  THEN SUBSTRING([AccountID], 1, 4)  END),
        Level4   AS (CASE WHEN LEN([AccountID]) >= 7  THEN SUBSTRING([AccountID], 1, 7)  END),
        Level5   AS (CASE WHEN LEN([AccountID]) >= 10 THEN SUBSTRING([AccountID], 1, 10) END),
        Level6   AS (CASE WHEN LEN([AccountID]) >= 13 THEN SUBSTRING([AccountID], 1, 14) END);

    EXEC (N'CREATE NONCLUSTERED INDEX IX_Account_Master1_Parent ON dbo.Account_Master1 (CompanyID, IsChildOf) INCLUDE (AccountTitle, IsHeadAccount, IsActive, TotLevel, nature);');
    EXEC (N'CREATE NONCLUSTERED INDEX IX_Account_Master1_Head ON dbo.Account_Master1 (CompanyID, IsHeadAccount, IsActive) INCLUDE (AccountTitle, TotLevel, nature, Type);');
END
GO
INSERT INTO dbo.Migration_Log (Step, Note)
SELECT '01_prepare', 'helper tables ready'
WHERE NOT EXISTS (SELECT 1 FROM dbo.Migration_Log WHERE Step = '01_prepare');
GO
PRINT 'Step 01 done: Migration_Log, Account_IdMap, FiscalYear_IdMap, FiscalYearOB.PreviousAccountID are ready.';
GO
GO

/* ################################ 02_fiscal_year ################################ */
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
GO

/* ################################ 03_chart_of_accounts ################################ */
USE [KSVJClone];
GO
/* ==========================================================================
   STEP 03 - chart of accounts      old company 12  ->  new company 1
   Source database name: [KSVJ]   (replace if the server uses another name)

   THE ACCOUNT IDS ARE COPIED AS THEY ARE (decided with the user: no id is changed)
       1 -> 1,  11 -> 11,  1101 -> 1101,  1101001 -> 1101001,  1308001001 -> 1308001001
     Every account keeps its id, its parent and its levels: the same hierarchy, the same numbers as in the old database.
     Account_IdMap still lists every account (old id = new id) so the checks and the reports can use it.
     The previous id is stored in:   Account_IdMap.OldAccountID   (every account)
                                      Account_Master1.AccountID1  (the same, on the account row)
                                      Account_Master1.IsChildOf1  (the previous parent)
   - Currency 161 (old country code of Pakistan) becomes currency 1 (PKR) of Currency_Mst.
   - TotLevel and Level1..Level6 of Account_Master1 are computed from the length of the id (redefined in step 01), so they are not inserted.
   ========================================================================== */
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Old int = 12, @New int = 1;

IF NOT EXISTS (SELECT 1 FROM dbo.Migration_Log WHERE Step = '02_fiscal_year')
BEGIN RAISERROR('Run step 02 first.', 16, 1); RETURN; END
IF EXISTS (SELECT 1 FROM dbo.Migration_Log WHERE Step = '03_chart_of_accounts')
BEGIN RAISERROR('Step 03 already ran (see Migration_Log).', 16, 1); RETURN; END
IF EXISTS (SELECT 1 FROM dbo.Account_Master1 WHERE CompanyID = @New)
BEGIN RAISERROR('Account_Master1 already has rows for company 1 - nothing copied.', 16, 1); RETURN; END
IF NOT EXISTS (SELECT 1 FROM sys.computed_columns WHERE object_id = OBJECT_ID('dbo.Account_Master1') AND name = 'TotLevel' AND definition LIKE '%(14)%')
BEGIN RAISERROR('Run step 01 again first (it puts the computed TotLevel / Level columns back to the original id lengths).', 16, 1); RETURN; END

IF OBJECT_ID('tempdb..#src') IS NOT NULL DROP TABLE #src;
IF OBJECT_ID('tempdb..#idx') IS NOT NULL DROP TABLE #idx;

/* ---------- 1. the old accounts of company 12 ---------- */
SELECT
    a.AccountID     COLLATE DATABASE_DEFAULT AS AccountID,
    a.IsChildOf     COLLATE DATABASE_DEFAULT AS IsChildOf,
    a.AccountTitle  COLLATE DATABASE_DEFAULT AS AccountTitle,
    a.nature        COLLATE DATABASE_DEFAULT AS nature,
    a.Type          COLLATE DATABASE_DEFAULT AS Type,
    a.IsHeadAccount COLLATE DATABASE_DEFAULT AS IsHeadAccount,
    a.IsTaxAccount  COLLATE DATABASE_DEFAULT AS IsTaxAccount,
    a.IsActive      COLLATE DATABASE_DEFAULT AS IsActive,
    a.TotLevel,
    a.Level1 COLLATE DATABASE_DEFAULT AS Level1, a.Level2 COLLATE DATABASE_DEFAULT AS Level2,
    a.Level3 COLLATE DATABASE_DEFAULT AS Level3, a.Level4 COLLATE DATABASE_DEFAULT AS Level4,
    a.Level5 COLLATE DATABASE_DEFAULT AS Level5, a.Level6 COLLATE DATABASE_DEFAULT AS Level6,
    a.trans_date, a.OpDebitBalance, a.OpCreditBalance, a.OpDebitDate, a.OpCreditDate,
    a.ObjReference  COLLATE DATABASE_DEFAULT AS ObjReference,
    a.ObjReference1 COLLATE DATABASE_DEFAULT AS ObjReference1,
    a.CurrencyID, a.CreatedOn, a.HoldPayment
INTO #src
FROM [KSVJ].dbo.Account_Master1 a
WHERE a.CompanyID = @Old AND a.AccountID IS NOT NULL AND LEN(a.AccountID) > 0;

DECLARE @srcCount int = (SELECT COUNT(*) FROM #src);
IF @srcCount = 0
BEGIN RAISERROR('No accounts found for company 12 in the old database.', 16, 1); RETURN; END

/* ---------- 2. old id -> new id for every id that is used (account, parent, Level1..Level5) ---------- */
SELECT v.OldId,
       CAST(v.OldId AS varchar(20)) AS NewId
INTO #idx
FROM (SELECT AccountID AS OldId FROM #src
      UNION SELECT IsChildOf FROM #src UNION SELECT Level1 FROM #src UNION SELECT Level2 FROM #src
      UNION SELECT Level3 FROM #src UNION SELECT Level4 FROM #src UNION SELECT Level5 FROM #src
      UNION SELECT Level6 FROM #src) v
WHERE v.OldId IS NOT NULL AND LEN(v.OldId) > 0;

-- the rule only knows the old id lengths 1, 2, 4, 7, 10 (13 would also work): stop on anything else
IF EXISTS (SELECT 1 FROM #idx WHERE LEN(OldId) NOT IN (1, 2, 4, 7, 10, 13) OR OldId LIKE '%[^0-9]%')
BEGIN
    SELECT OldId AS IdWithUnexpectedShape FROM #idx WHERE LEN(OldId) NOT IN (1, 2, 4, 7, 10, 13) OR OldId LIKE '%[^0-9]%';
    RAISERROR('Some account ids do not follow the 1 / 2 / 4 / 7 / 10 digit levels. Nothing changed.', 16, 1); RETURN;
END
IF EXISTS (SELECT NewId FROM #idx GROUP BY NewId HAVING COUNT(*) > 1)
BEGIN RAISERROR('Duplicate generated ids. Nothing changed.', 16, 1); RETURN; END
IF EXISTS (SELECT 1 FROM #idx WHERE LEN(NewId) > 14)
BEGIN RAISERROR('A generated id is longer than the 14 characters of the account id column. Nothing changed.', 16, 1); RETURN; END

DECLARE @heads int = (SELECT COUNT(*) FROM #src WHERE IsHeadAccount = 'Y');
DECLARE @ledgers int = (SELECT COUNT(*) FROM #src WHERE IsHeadAccount <> 'Y' OR IsHeadAccount IS NULL);
DECLARE @dst int;

BEGIN TRY
    BEGIN TRAN;

    /* ---- the cross reference first ---- */
    INSERT INTO dbo.Account_IdMap
        (OldCompanyID, NewCompanyID, OldAccountID, NewAccountID, AccountTitle, IsHeadAccount,
         OldParentID, NewParentID, OldTotLevel, NewTotLevel, IdRule)
    SELECT @Old, @New, s.AccountID, i.NewId, s.AccountTitle, s.IsHeadAccount,
           s.IsChildOf, p.NewId, s.TotLevel, s.TotLevel,
           'Id copied as it is'
    FROM #src s
    JOIN #idx i ON i.OldId = s.AccountID
    LEFT JOIN #idx p ON p.OldId = s.IsChildOf;

    /* ---- all accounts: same row, new ids ---- */
    INSERT INTO dbo.Account_Master1
        (AccountID, CompanyID, AccountIDmw, IsChildOf, AccountTitle, nature, Type, IsHeadAccount, IsTaxAccount, IsActive,
         trans_date,
         AccountID1, IsChildOf1, AccountTitle1,
         OpDebitBalance, OpCreditBalance, OpDebitDate, OpCreditDate, ObjReference, ObjReference1,
         CurrencyID, CreatedOn, HoldPayment, IsFixedAsset, DefaultAssetCategoryId)
    SELECT
         i.NewId, @New, NULL, p.NewId, s.AccountTitle, s.nature, s.Type, s.IsHeadAccount, s.IsTaxAccount, s.IsActive,
         s.trans_date,
         s.AccountID, s.IsChildOf, s.AccountTitle,
         s.OpDebitBalance, s.OpCreditBalance, s.OpDebitDate, s.OpCreditDate, s.ObjReference, s.ObjReference1,
         CASE WHEN s.CurrencyID = 161 THEN 1 ELSE s.CurrencyID END, s.CreatedOn, s.HoldPayment, 0, NULL
    FROM #src s
    JOIN #idx i ON i.OldId = s.AccountID
    LEFT JOIN #idx p  ON p.OldId  = s.IsChildOf
    ;

    SELECT @dst = COUNT(*) FROM dbo.Account_Master1 WHERE CompanyID = @New;

    IF @dst <> @srcCount OR (SELECT COUNT(*) FROM dbo.Account_IdMap WHERE NewCompanyID = @New) <> @srcCount
        RAISERROR('Account count mismatch (%d of %d). Rolled back.', 16, 1, @dst, @srcCount);

    INSERT INTO dbo.Migration_Log (Step, RowsCopied, Note)
    VALUES ('03_chart_of_accounts', @dst, CONCAT('groups: ', @heads, ', ledgers: ', @ledgers, ' (ids copied as they are)'));
    COMMIT TRAN;
    PRINT CONCAT('Step 03 done: ', @dst, ' accounts (', @heads, ' groups, ', @ledgers, ' ledgers) with the new ids.');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRAN;
    DECLARE @Err nvarchar(2000) = ERROR_MESSAGE();
    THROW 50003, @Err, 1;
END CATCH
GO

/* ---- look at the result ---- */
SELECT TOP 40 OldAccountID AS PreviousId, NewAccountID AS NewId, IsHeadAccount, OldParentID, NewParentID, LEFT(AccountTitle, 40) AS Title, IdRule
FROM dbo.Account_IdMap WHERE NewCompanyID = 1 ORDER BY OldAccountID;

SELECT IdRule, COUNT(*) AS Accounts FROM dbo.Account_IdMap WHERE NewCompanyID = 1 GROUP BY IdRule ORDER BY 2 DESC;
GO
GO

/* ################################ 04_opening_balances ################################ */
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
GO

/* ################################ 05_vouchers ################################ */
USE [KSVJClone];
GO
/* ==========================================================================
   Generated from the real column lists of KSVJ (old) and KSVJClone (new).
   Source database name: [KSVJ]   Target database name: [KSVJClone]
   (if the server uses other names, replace them everywhere in this file)
   Company: old 12  ->  new 1.   Row ids are kept (same VoucherId, VoucherDetailId, AccountTransactionId).
   ========================================================================== */
/* STEP 05 - voucher types, voucher headers (Account_VoucherEMaster) and voucher lines (Account_VoucherEDetail)
   Previous account id is kept in:  Account_VoucherEMaster.AccountId   and   Account_VoucherEDetail.xAccountId
   New account id is in:            ...AccountIDNew  (the column the application uses)                     */
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Old int = 12, @New int = 1;

IF NOT EXISTS (SELECT 1 FROM dbo.Migration_Log WHERE Step = '03_chart_of_accounts')
BEGIN RAISERROR('Run step 03 (chart of accounts) first.', 16, 1); RETURN; END
IF NOT EXISTS (SELECT 1 FROM dbo.Migration_Log WHERE Step = '02_fiscal_year')
BEGIN RAISERROR('Run step 02 (fiscal years) first.', 16, 1); RETURN; END
IF EXISTS (SELECT 1 FROM dbo.Migration_Log WHERE Step = '05_vouchers')
BEGIN RAISERROR('Step 05 already ran (see Migration_Log).', 16, 1); RETURN; END
IF EXISTS (SELECT 1 FROM dbo.Account_VoucherEMaster WHERE CompanyId = @New) OR EXISTS (SELECT 1 FROM dbo.Account_VoucherEDetail WHERE CompanyId = @New)
BEGIN RAISERROR('Account_VoucherEMaster / Account_VoucherEDetail already hold rows for company 1 - nothing copied.', 16, 1); RETURN; END

-- Account columns that this script does not translate must be empty in the source (they are, today)
IF EXISTS (SELECT 1 FROM [KSVJ].dbo.VoucherEMaster WHERE CompanyId = @Old AND (NULLIF(SalesTaxAcc,'') IS NOT NULL OR NULLIF(WHTAcc,'') IS NOT NULL))
BEGIN RAISERROR('VoucherEMaster.SalesTaxAcc / WHTAcc contain account ids: they would need translating too. Stopped.', 16, 1); RETURN; END

DECLARE @srcM int = (SELECT COUNT(*) FROM [KSVJ].dbo.VoucherEMaster WHERE CompanyId = @Old);
DECLARE @srcD int = (SELECT COUNT(*) FROM [KSVJ].dbo.VoucherEDetail d WHERE d.CompanyId = @Old AND EXISTS (SELECT 1 FROM [KSVJ].dbo.VoucherEMaster v WHERE v.VoucherId = d.VoucherId AND v.CompanyId = @Old));
DECLARE @dstM int, @dstD int;

BEGIN TRY
    BEGIN TRAN;

    -- voucher types (not company specific)
    INSERT INTO dbo.Account_VoucherType (VoucherCode, VoucherName, VoucherNameOld)
    SELECT vt.VoucherCode, vt.VoucherName, vt.VoucherNameOld FROM [KSVJ].dbo.Account_VoucherType vt
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Account_VoucherType x WHERE x.VoucherCode = vt.VoucherCode COLLATE DATABASE_DEFAULT);

    -- voucher headers
    SET IDENTITY_INSERT dbo.Account_VoucherEMaster ON;
    INSERT INTO dbo.Account_VoucherEMaster
    (
    [VoucherId],
    [TransDate],
    [VoucherDate],
    [Narration],
    [AccountId],
    [AccountIDNew],
    [CompanyId],
    [FiscalYearId],
    [SessionID],
    [AdvanceId],
    [CountryId],
    [VoucherType],
    [SalesTaxRate],
    [SalesTaxAcc],
    [SalesTaxAmt],
    [IsPost],
    [InvoiceNo],
    [InvoiceDate],
    [Currencyid],
    [ExchangeRate],
    [TempJobId],
    [PDC],
    [CashBAnk],
    [ChequeNo],
    [ChequeDate],
    [TaxVoucher],
    [HoldPayment],
    [InvoiceId],
    [CreatedOn],
    [LastUpdateOn],
    [LastUpdateBy],
    [WHTAccountId],
    [WHTRate],
    [WHTValue]
    )
    SELECT
    v.[VoucherId],
    v.[TransDate],
    v.[VoucherDate],
    v.[Narration],
    v.[AccountIDNew] COLLATE DATABASE_DEFAULT,
    ISNULL(mA.NewAccountID, v.[AccountIDNew] COLLATE DATABASE_DEFAULT),
    @New,
    fy.FiscalYearId,
    v.[SessionID],
    v.[AdvancePaymentID],
    v.[CountryId],
    v.[VoucherType],
    v.[SalesTaxRate],
    v.[SalesTaxAcc],
    v.[SalesTaxAmt],
    v.[IsPost],
    v.[InvoiceNo],
    v.[InvoiceDate],
    CASE WHEN v.[Currencyid] = '161' THEN '1' ELSE v.[Currencyid] END,
    TRY_CONVERT(numeric(18,4), v.[USDExchangeRate]),
    v.[TempJobId],
    v.[PDC],
    v.[CashBAnk],
    v.[ChequeNo],
    v.[ChequeDate],
    v.[TaxVoucher],
    v.[HoldPayment],
    v.[InvoiceId],
    v.[TransDate],
    v.[LastUpdateDate],
    TRY_CAST(v.[LastUpdateUser] AS int),
    v.[WHTAcc],
    v.[WHTRate],
    v.[WHTAmt]
    FROM [KSVJ].dbo.VoucherEMaster v
    LEFT JOIN dbo.Account_IdMap mA ON mA.OldCompanyID = @Old AND mA.OldAccountID = v.[AccountIDNew] COLLATE DATABASE_DEFAULT
OUTER APPLY (SELECT TOP 1 f.FiscalYearId
             FROM dbo.FiscalYear f
             WHERE f.CompanyID = CAST(@New AS varchar(50))
               AND COALESCE(v.[VoucherDate], v.[TransDate]) >= f.StartDate AND COALESCE(v.[VoucherDate], v.[TransDate]) < DATEADD(DAY, 1, f.EndDate)
             ORDER BY f.StartDate DESC) fy
    WHERE v.CompanyId = @Old;
    SET IDENTITY_INSERT dbo.Account_VoucherEMaster OFF;

    -- voucher lines
    SET IDENTITY_INSERT dbo.Account_VoucherEDetail ON;
    INSERT INTO dbo.Account_VoucherEDetail
    (
    [VoucherDetailId],
    [VoucherId],
    [xAccountId],
    [AccountIDNew],
    [ContraAccountId],
    [PortId],
    [Narration],
    [Debit],
    [Credit],
    [JobId],
    [JobNo],
    [CurrencyId],
    [ExchangeRate],
    [IsPostDated],
    [PaymentType],
    [ChequeNo],
    [ChequeDate],
    [IsIssued],
    [IssueDate],
    [IsCleared],
    [ClearedDate],
    [IsBounced],
    [BouncedRemarks],
    [CompanyId],
    [LastUpdateBy],
    [LastUpdateOn],
    [HBLId],
    [BookingId],
    [SaleID],
    [PDC],
    [DEL],
    [BrokerID],
    [CounterID],
    [TaxID],
    [GULZARID],
    [InventoryID],
    [InventoryDetId]
    )
    SELECT
    d.[VoucherDetailId],
    d.[VoucherId],
    d.[AccountIDNew] COLLATE DATABASE_DEFAULT,
    ISNULL(mA.NewAccountID, d.[AccountIDNew] COLLATE DATABASE_DEFAULT),
    ISNULL(mB.NewAccountID, d.[AccountIDSecond] COLLATE DATABASE_DEFAULT),
    d.[PortId],
    d.[Narration],
    d.[Debit],
    d.[Credit],
    d.[JobId],
    d.[JobNo],
    ISNULL(CASE WHEN d.[CurrencyCode] = '161' THEN '1' ELSE d.[CurrencyCode] END, '1'),
    d.[ExchangeRate],
    d.[IsPostDated],
    d.[PaymentType],
    d.[ChequeNumber],
    d.[ChequeDate],
    d.[IsIssued],
    d.[IssueDate],
    d.[IsCleared],
    d.[ClearedDate],
    d.[IsBounced],
    d.[BouncedRemarks],
    @New,
    d.[LastUpdateUser],
    d.[LastUpdateDate],
    d.[HBLId],
    d.[BookingId],
    d.[SaleID],
    d.[PDC],
    d.[DEL],
    d.[BrokerID],
    d.[CounterID],
    d.[TaxID],
    d.[GULZARID],
    d.[InventoryID],
    d.[InventoryDetId]
    FROM [KSVJ].dbo.VoucherEDetail d
    LEFT JOIN dbo.Account_IdMap mA ON mA.OldCompanyID = @Old AND mA.OldAccountID = d.[AccountIDNew] COLLATE DATABASE_DEFAULT
    LEFT JOIN dbo.Account_IdMap mB ON mB.OldCompanyID = @Old AND mB.OldAccountID = d.[AccountIDSecond] COLLATE DATABASE_DEFAULT
    WHERE d.CompanyId = @Old
      AND EXISTS (SELECT 1 FROM [KSVJ].dbo.VoucherEMaster v WHERE v.VoucherId = d.VoucherId AND v.CompanyId = @Old);
    SET IDENTITY_INSERT dbo.Account_VoucherEDetail OFF;

    SELECT @dstM = COUNT(*) FROM dbo.Account_VoucherEMaster WHERE CompanyId = @New;
    SELECT @dstD = COUNT(*) FROM dbo.Account_VoucherEDetail WHERE CompanyId = @New;
    IF @dstM <> @srcM OR @dstD <> @srcD
        RAISERROR('Row count mismatch: headers %d of %d, lines %d of %d. Rolled back.', 16, 1, @dstM, @srcM, @dstD, @srcD);

    IF EXISTS (SELECT 1 FROM dbo.Account_VoucherEDetail d WHERE d.CompanyId = @New AND d.AccountIDNew IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Account_Master1 a WHERE a.CompanyID = @New AND a.AccountID = d.AccountIDNew))
        RAISERROR('Voucher lines use an account that does not exist in Account_Master1. Rolled back.', 16, 1);

    INSERT INTO dbo.Migration_Log (Step, RowsCopied, Note) VALUES ('05_vouchers', @dstM + @dstD, CONCAT('headers ', @dstM, ', lines ', @dstD));
    COMMIT TRAN;
    PRINT CONCAT('Step 05 done: ', @dstM, ' voucher headers, ', @dstD, ' voucher lines.');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRAN;
    DECLARE @Err nvarchar(2000) = ERROR_MESSAGE();
    THROW 50005, @Err, 1;
END CATCH
GO
GO

/* ################################ 06_transactions ################################ */
USE [KSVJClone];
GO
/* ==========================================================================
   Generated from the real column lists of KSVJ (old) and KSVJClone (new).
   Source database name: [KSVJ]   Target database name: [KSVJClone]
   (if the server uses other names, replace them everywhere in this file)
   Company: old 12  ->  new 1.   Row ids are kept (same VoucherId, VoucherDetailId, AccountTransactionId).
   ========================================================================== */
/* STEP 06 - account transactions (Account_Transaction = the ledger)
   Previous account id is kept in:  Account_Transaction.AccountID
   New account id is in:            Account_Transaction.AccountIDNew  (the column the application uses)
   FiscalYearId is worked out from the voucher date.                                                   */
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Old int = 12, @New int = 1;

IF NOT EXISTS (SELECT 1 FROM dbo.Migration_Log WHERE Step = '05_vouchers')
BEGIN RAISERROR('Run step 05 (vouchers) first.', 16, 1); RETURN; END
IF EXISTS (SELECT 1 FROM dbo.Migration_Log WHERE Step = '06_transactions')
BEGIN RAISERROR('Step 06 already ran (see Migration_Log).', 16, 1); RETURN; END
IF EXISTS (SELECT 1 FROM dbo.Account_Transaction WHERE CompanyId = @New)
BEGIN RAISERROR('Account_Transaction already holds rows for company 1 - nothing copied.', 16, 1); RETURN; END

-- the new table keeps 2 decimals (the old one 4): stop if any amount would be rounded
IF EXISTS (SELECT 1 FROM [KSVJ].dbo.Account_Transaction WHERE CompanyId = @Old AND (Debit <> ROUND(Debit, 2) OR Credit <> ROUND(Credit, 2)))
BEGIN RAISERROR('Some amounts have more than 2 decimals; the new table would round them. Stopped.', 16, 1); RETURN; END

DECLARE @src int = (SELECT COUNT(*) FROM [KSVJ].dbo.Account_Transaction WHERE CompanyId = @Old);
DECLARE @dst int;

BEGIN TRY
    BEGIN TRAN;

    SET IDENTITY_INSERT dbo.Account_Transaction ON;
    INSERT INTO dbo.Account_Transaction
    (
    [AccountTransactionId],
    [TransDate],
    [FiscalYearId],
    [AccountID],
    [AccountIDNew],
    [ContraAccountId],
    [AccuntIdSecond],
    [SessionID],
    [TransactionDate],
    [Narration],
    [ExchangeRate],
    [CurrencyID],
    [Debit],
    [Credit],
    [VoucherId],
    [VoucherDetailId],
    [ServiceMasterId],
    [ServiceDetailId],
    [MasterId],
    [DriverID],
    [DetailId],
    [InvoiceNo],
    [InvoiceId],
    [InvoiceDetId],
    [InvoiceDate],
    [SaleID],
    [CreditNoteId],
    [CreditNoteDetailId],
    [QtyIn],
    [QtyOut],
    [Rate],
    [BookingId],
    [JobId],
    [JobNo],
    [DebitNoteId],
    [DebitNoteDetailId],
    [faDebitNoteId],
    [faDebitNoteDetailId],
    [faCreditNoteId],
    [faCreditNoteDetailId],
    [HBLId],
    [TransTag],
    [CompanyId],
    [CountryId],
    [LastUpdateUser],
    [LastUpdateDate],
    [PDC],
    [IsCleared],
    [ClearedDate],
    [IsBounced],
    [BouncedRemarks],
    [ChequeNo],
    [ChequeDate],
    [EnteryBatch],
    [BrokerID],
    [CounterID],
    [TaxID],
    [GULZARID],
    [HoldPayment],
    [InventoryId],
    [InventoryDetId],
    [PONo],
    [PODetId],
    [VendorId],
    [CustomerId],
    [AdvanceID]
    )
    SELECT
    t.[AccountTransactionId],
    t.[TransDate],
    fy.FiscalYearId,
    t.[AccountIDNew] COLLATE DATABASE_DEFAULT,
    ISNULL(mA.NewAccountID, t.[AccountIDNew] COLLATE DATABASE_DEFAULT),
    ISNULL(mB.NewAccountID, t.[ContraAccountId] COLLATE DATABASE_DEFAULT),
    ISNULL(mC.NewAccountID, t.[AccuntIdSecond] COLLATE DATABASE_DEFAULT),
    t.[SessionID],
    t.[TransactionDate],
    t.[Narration],
    t.[ExchangeRate],
    CASE WHEN t.[CurrencyID] = 161 THEN 1 ELSE t.[CurrencyID] END,
    t.[Debit],
    t.[Credit],
    t.[VoucherId],
    t.[VoucherDetailId],
    t.[ServiceMasterId],
    t.[ServiceDetailId],
    t.[MasterId],
    t.[DriverID],
    t.[DetailId],
    t.[InvoiceNo],
    t.[InvoiceId],
    t.[InvoiceDetId],
    t.[InvoiceDate],
    t.[SaleID],
    t.[CreditNoteId],
    t.[CreditNoteDetailId],
    t.[QtyIn],
    t.[QtyOut],
    t.[Rate],
    t.[BookingId],
    t.[JobId],
    t.[JobNo],
    t.[DebitNoteId],
    t.[DebitNoteDetailId],
    t.[faDebitNoteId],
    t.[faDebitNoteDetailId],
    t.[faCreditNoteId],
    t.[faCreditNoteDetailId],
    t.[HBLId],
    t.[TransTag],
    @New,
    t.[CountryId],
    t.[LastUpdateUser],
    t.[LastUpdateDate],
    t.[PDC],
    t.[IsCleared],
    t.[ClearedDate],
    t.[IsBounced],
    t.[BouncedRemarks],
    t.[ChequeNo],
    t.[ChequeDate],
    t.[EnteryBatch],
    t.[BrokerID],
    t.[CounterID],
    t.[TaxID],
    t.[GULZARID],
    t.[HoldPayment],
    t.[InventoryId],
    t.[InventoryDetId],
    t.[PONo],
    t.[PODetId],
    t.[VendorId],
    t.[CustomerId],
    t.[AdvancePaymentID]
    FROM [KSVJ].dbo.Account_Transaction t
    LEFT JOIN [KSVJ].dbo.VoucherEMaster vm ON vm.VoucherId = t.VoucherId
    LEFT JOIN dbo.Account_IdMap mA ON mA.OldCompanyID = @Old AND mA.OldAccountID = t.[AccountIDNew] COLLATE DATABASE_DEFAULT
    LEFT JOIN dbo.Account_IdMap mB ON mB.OldCompanyID = @Old AND mB.OldAccountID = t.[ContraAccountId] COLLATE DATABASE_DEFAULT
    LEFT JOIN dbo.Account_IdMap mC ON mC.OldCompanyID = @Old AND mC.OldAccountID = t.[AccuntIdSecond] COLLATE DATABASE_DEFAULT
OUTER APPLY (SELECT TOP 1 f.FiscalYearId
             FROM dbo.FiscalYear f
             WHERE f.CompanyID = CAST(@New AS varchar(50))
               AND COALESCE(vm.[VoucherDate], t.[TransactionDate], t.[TransDate]) >= f.StartDate AND COALESCE(vm.[VoucherDate], t.[TransactionDate], t.[TransDate]) < DATEADD(DAY, 1, f.EndDate)
             ORDER BY f.StartDate DESC) fy
    WHERE t.CompanyId = @Old;
    SET IDENTITY_INSERT dbo.Account_Transaction OFF;

    SELECT @dst = COUNT(*) FROM dbo.Account_Transaction WHERE CompanyId = @New;
    IF @dst <> @src
        RAISERROR('Row count mismatch: %d of %d transactions. Rolled back.', 16, 1, @dst, @src);

    IF EXISTS (SELECT 1 FROM dbo.Account_Transaction x WHERE x.CompanyId = @New AND x.AccountIDNew IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Account_Master1 a WHERE a.CompanyID = @New AND a.AccountID = x.AccountIDNew))
        RAISERROR('Transactions use an account that does not exist in Account_Master1. Rolled back.', 16, 1);

    INSERT INTO dbo.Migration_Log (Step, RowsCopied, Note)
    VALUES ('06_transactions', @dst, CONCAT('transactions ', @dst, ', without fiscal year: ', (SELECT COUNT(*) FROM dbo.Account_Transaction WHERE CompanyId = @New AND FiscalYearId IS NULL)));
    COMMIT TRAN;
    PRINT CONCAT('Step 06 done: ', @dst, ' transactions.');
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRAN;
    DECLARE @Err nvarchar(2000) = ERROR_MESSAGE();
    THROW 50006, @Err, 1;
END CATCH
GO
GO

/* ################################ 07_indexes ################################ */
USE [KSVJClone];
GO
/* ==========================================================================
   STEP 07 - indexes for the accounting tables
   The new database only had primary keys on these tables. These are the indexes of the old database
   (same keys) plus a few for the new columns (FiscalYearId, previous account id).
   Safe to run more than once: an index is only created when it does not exist.
   Run it after the data is copied (steps 02 to 06); building indexes on filled tables is quicker.
   ========================================================================== */
SET NOCOUNT ON;

-- ---------------------------------------------------------------- Account_Master1
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Master1_Parent' AND object_id = OBJECT_ID('dbo.Account_Master1'))
    CREATE NONCLUSTERED INDEX IX_Account_Master1_Parent
    ON dbo.Account_Master1 (CompanyID, IsChildOf) INCLUDE (AccountTitle, IsHeadAccount, IsActive, TotLevel, nature);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Master1_Head' AND object_id = OBJECT_ID('dbo.Account_Master1'))
    CREATE NONCLUSTERED INDEX IX_Account_Master1_Head
    ON dbo.Account_Master1 (CompanyID, IsHeadAccount, IsActive) INCLUDE (AccountTitle, TotLevel, nature, Type);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Master1_PreviousId' AND object_id = OBJECT_ID('dbo.Account_Master1'))
    CREATE NONCLUSTERED INDEX IX_Account_Master1_PreviousId
    ON dbo.Account_Master1 (CompanyID, AccountID1);          -- previous account id -> account
GO

-- ---------------------------------------------------------------- Account_Transaction
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Transaction_Company_Account' AND object_id = OBJECT_ID('dbo.Account_Transaction'))
    CREATE NONCLUSTERED INDEX IX_Account_Transaction_Company_Account
    ON dbo.Account_Transaction (CompanyId, AccountIDNew)
    INCLUDE (TransDate, Debit, Credit, VoucherId, VoucherDetailId, ContraAccountId, ChequeNo, InvoiceNo, TransTag);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Transaction_Date' AND object_id = OBJECT_ID('dbo.Account_Transaction'))
    CREATE NONCLUSTERED INDEX IX_Account_Transaction_Date
    ON dbo.Account_Transaction (TransDate) INCLUDE (CompanyId, AccountIDNew, Debit, Credit);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Transaction_Voucher' AND object_id = OBJECT_ID('dbo.Account_Transaction'))
    CREATE NONCLUSTERED INDEX IX_Account_Transaction_Voucher
    ON dbo.Account_Transaction (VoucherId, VoucherDetailId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Transaction_FiscalYear' AND object_id = OBJECT_ID('dbo.Account_Transaction'))
    CREATE NONCLUSTERED INDEX IX_Account_Transaction_FiscalYear
    ON dbo.Account_Transaction (CompanyId, FiscalYearId) INCLUDE (AccountIDNew, Debit, Credit);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Transaction_PreviousId' AND object_id = OBJECT_ID('dbo.Account_Transaction'))
    CREATE NONCLUSTERED INDEX IX_Account_Transaction_PreviousId
    ON dbo.Account_Transaction (CompanyId, AccountID);        -- previous account id -> transactions
GO

-- ---------------------------------------------------------------- Account_VoucherEMaster
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_VoucherEMaster_Account' AND object_id = OBJECT_ID('dbo.Account_VoucherEMaster'))
    CREATE NONCLUSTERED INDEX IX_Account_VoucherEMaster_Account
    ON dbo.Account_VoucherEMaster (AccountId, CompanyId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_VoucherEMaster_Date' AND object_id = OBJECT_ID('dbo.Account_VoucherEMaster'))
    CREATE NONCLUSTERED INDEX IX_Account_VoucherEMaster_Date
    ON dbo.Account_VoucherEMaster (CompanyId, VoucherDate) INCLUDE (VoucherType, IsPost, AccountIDNew);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_VoucherEMaster_FiscalYear' AND object_id = OBJECT_ID('dbo.Account_VoucherEMaster'))
    CREATE NONCLUSTERED INDEX IX_Account_VoucherEMaster_FiscalYear
    ON dbo.Account_VoucherEMaster (CompanyId, FiscalYearId) INCLUDE (VoucherType, VoucherDate);
GO

-- ---------------------------------------------------------------- Account_VoucherEDetail
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_VoucherEDetail' AND object_id = OBJECT_ID('dbo.Account_VoucherEDetail'))
    CREATE NONCLUSTERED INDEX IX_Account_VoucherEDetail
    ON dbo.Account_VoucherEDetail (VoucherId, AccountIDNew, CompanyId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_VoucherEDetail_Account' AND object_id = OBJECT_ID('dbo.Account_VoucherEDetail'))
    CREATE NONCLUSTERED INDEX IX_Account_VoucherEDetail_Account
    ON dbo.Account_VoucherEDetail (CompanyId, AccountIDNew) INCLUDE (VoucherId, Debit, Credit);
GO

-- ---------------------------------------------------------------- FiscalYear / FiscalYearOB (unique, as in the old database)
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_FiscalYear' AND object_id = OBJECT_ID('dbo.FiscalYear'))
    CREATE UNIQUE NONCLUSTERED INDEX IX_FiscalYear ON dbo.FiscalYear (CompanyID, YearName);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_FiscalYearOB' AND object_id = OBJECT_ID('dbo.FiscalYearOB'))
    CREATE UNIQUE NONCLUSTERED INDEX IX_FiscalYearOB ON dbo.FiscalYearOB (CompanyID, AccountID, FiscalYearId);
GO

-- ---------------------------------------------------------------- statistics
UPDATE STATISTICS dbo.Account_Master1;
UPDATE STATISTICS dbo.Account_Transaction;
UPDATE STATISTICS dbo.Account_VoucherEMaster;
UPDATE STATISTICS dbo.Account_VoucherEDetail;
UPDATE STATISTICS dbo.FiscalYear;
UPDATE STATISTICS dbo.FiscalYearOB;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Migration_Log WHERE Step = '07_indexes')
    INSERT INTO dbo.Migration_Log (Step, Note) VALUES ('07_indexes', 'indexes created');
GO
PRINT 'Step 07 done: indexes are in place.';
GO

SELECT t.name AS TableName, i.name AS IndexName, i.type_desc, i.is_unique
FROM sys.indexes i JOIN sys.tables t ON t.object_id = i.object_id
WHERE t.name IN ('Account_Master1','Account_Transaction','Account_VoucherEMaster','Account_VoucherEDetail','FiscalYear','FiscalYearOB')
  AND i.name IS NOT NULL
ORDER BY t.name, i.name;
GO
GO

/* ################################ 08_verify ################################ */
USE [KSVJClone];
GO
/* ==========================================================================
   STEP 08 - checks (read only: this script changes nothing)
   Compares the old database (company 12) with the new one (company 1) and checks the previous-id <-> new-id links.
   Source database name: [KSVJ]   (replace if the server uses another name)
   Every line of the first result must say PASS.
   ========================================================================== */
SET NOCOUNT ON;

DECLARE @Old int = 12, @New int = 1;

-- the checks use the helper tables of step 01 and the copied data: before the migration there is nothing to check
IF OBJECT_ID('dbo.Migration_Log') IS NULL OR OBJECT_ID('dbo.Account_IdMap') IS NULL OR OBJECT_ID('dbo.FiscalYear_IdMap') IS NULL
BEGIN
    SELECT 'The migration has not been run yet (the helper tables of step 01 do not exist). Nothing to verify - run steps 01 to 07 first.' AS Message;
    RETURN;
END

IF NOT EXISTS (SELECT 1 FROM dbo.Migration_Log WHERE Step = '06_transactions')
BEGIN
    SELECT 'Steps 01 to 06 have not all finished yet (see Migration_Log below). Run them first, then run this check.' AS Message;
    SELECT Step, RunOn, RowsCopied, Note FROM dbo.Migration_Log ORDER BY LogId;
    RETURN;
END

IF OBJECT_ID('tempdb..#r') IS NOT NULL DROP TABLE #r;
CREATE TABLE #r (Seq int IDENTITY(1,1), CheckName varchar(140), Expected varchar(60), Actual varchar(60), Result varchar(4));

-- helper: compare two numbers
DECLARE @a numeric(24,2), @b numeric(24,2);

/* ---------------- counts ---------------- */
SELECT @a = COUNT(*) FROM [KSVJ].dbo.FiscalYear WHERE CompanyID = CAST(@Old AS varchar(50));
SELECT @b = COUNT(*) FROM dbo.FiscalYear_IdMap m
            JOIN dbo.FiscalYear f ON f.FiscalYearId = m.NewFiscalYearId AND f.CompanyID = CAST(@New AS varchar(50))
            WHERE m.OldCompanyID = @Old;
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Fiscal years copied', @a, @b, CASE WHEN @a = @b THEN 'PASS' ELSE 'FAIL' END);

SELECT @b = COUNT(*) FROM dbo.FiscalYear f
            WHERE f.CompanyID = CAST(@New AS varchar(50))
              AND NOT EXISTS (SELECT 1 FROM dbo.FiscalYear_IdMap m WHERE m.NewCompanyID = @New AND m.NewFiscalYearId = f.FiscalYearId);
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Earlier fiscal years added by the migration (for vouchers dated before the first year)', '-', @b, 'INFO');

SELECT @a = COUNT(*) FROM [KSVJ].dbo.Account_Master1 WHERE CompanyID = @Old AND LEN(AccountID) > 0;
SELECT @b = COUNT(*) FROM dbo.Account_Master1 WHERE CompanyID = @New;
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Accounts copied', @a, @b, CASE WHEN @a = @b THEN 'PASS' ELSE 'FAIL' END);

-- every account id must be exactly its previous id (the ids are copied as they are)
SELECT @b = COUNT(*) FROM dbo.Account_Master1 a WHERE a.CompanyID = @New AND a.AccountID <> a.AccountID1;
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Account ids that differ from the old id', 0, @b, CASE WHEN @b = 0 THEN 'PASS' ELSE 'FAIL' END);

SELECT @b = COUNT(*) FROM dbo.Account_IdMap m WHERE m.NewCompanyID = @New AND NOT EXISTS (SELECT 1 FROM dbo.Account_Master1 a WHERE a.CompanyID = @New AND a.AccountID = m.NewAccountID);
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Map rows without an account', 0, @b, CASE WHEN @b = 0 THEN 'PASS' ELSE 'FAIL' END);

SELECT @b = COUNT(*) FROM dbo.Account_Master1 a WHERE a.CompanyID = @New AND NOT EXISTS (SELECT 1 FROM dbo.Account_IdMap m WHERE m.NewCompanyID = @New AND m.NewAccountID = a.AccountID);
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Accounts without a map row', 0, @b, CASE WHEN @b = 0 THEN 'PASS' ELSE 'FAIL' END);

SELECT @b = COUNT(*) FROM dbo.Account_Master1 a WHERE a.CompanyID = @New AND a.AccountID1 IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM dbo.Account_IdMap m WHERE m.NewCompanyID = @New AND m.NewAccountID = a.AccountID AND m.OldAccountID = a.AccountID1);
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Account rows whose previous id (AccountID1) disagrees with the map', 0, @b, CASE WHEN @b = 0 THEN 'PASS' ELSE 'FAIL' END);

/* ---------------- opening balances ---------------- */
-- rows of fiscal years that were not copied (old ids 0 and 20, only zero placeholder rows) are left out on both sides
SELECT @a = COUNT(*), @b = 0 FROM [KSVJ].dbo.FiscalYearOB o WHERE o.CompanyID = @Old AND EXISTS (SELECT 1 FROM dbo.FiscalYear f WHERE f.FiscalYearId = o.FiscalYearId AND f.CompanyID = CAST(@New AS varchar(50)));
SELECT @b = COUNT(*) FROM dbo.FiscalYearOB WHERE CompanyID = @New;
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Opening balance rows', @a, @b, CASE WHEN @a = @b THEN 'PASS' ELSE 'FAIL' END);

SELECT @a = ISNULL(SUM(Debit),0) FROM [KSVJ].dbo.FiscalYearOB o WHERE o.CompanyID = @Old AND EXISTS (SELECT 1 FROM dbo.FiscalYear f WHERE f.FiscalYearId = o.FiscalYearId AND f.CompanyID = CAST(@New AS varchar(50)));
SELECT @b = ISNULL(SUM(Debit),0) FROM dbo.FiscalYearOB WHERE CompanyID = @New;
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Opening balance total debit', @a, @b, CASE WHEN @a = @b THEN 'PASS' ELSE 'FAIL' END);

SELECT @a = ISNULL(SUM(Credit),0) FROM [KSVJ].dbo.FiscalYearOB o WHERE o.CompanyID = @Old AND EXISTS (SELECT 1 FROM dbo.FiscalYear f WHERE f.FiscalYearId = o.FiscalYearId AND f.CompanyID = CAST(@New AS varchar(50)));
SELECT @b = ISNULL(SUM(Credit),0) FROM dbo.FiscalYearOB WHERE CompanyID = @New;
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Opening balance total credit', @a, @b, CASE WHEN @a = @b THEN 'PASS' ELSE 'FAIL' END);

SELECT @b = COUNT(*) FROM dbo.FiscalYearOB o WHERE o.CompanyID = @New
   AND NOT EXISTS (SELECT 1 FROM dbo.Account_IdMap m WHERE m.NewCompanyID = @New AND m.OldAccountID = o.PreviousAccountID AND m.NewAccountID = o.AccountID);
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Opening balance rows whose previous id disagrees with the map', 0, @b, CASE WHEN @b = 0 THEN 'PASS' ELSE 'FAIL' END);

/* ---------------- vouchers ---------------- */
SELECT @a = COUNT(*) FROM [KSVJ].dbo.VoucherEMaster WHERE CompanyId = @Old;
SELECT @b = COUNT(*) FROM dbo.Account_VoucherEMaster WHERE CompanyId = @New;
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Voucher headers', @a, @b, CASE WHEN @a = @b THEN 'PASS' ELSE 'FAIL' END);

SELECT @a = COUNT(*) FROM [KSVJ].dbo.VoucherEDetail WHERE CompanyId = @Old;
SELECT @b = COUNT(*) FROM dbo.Account_VoucherEDetail WHERE CompanyId = @New;
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Voucher lines', @a, @b, CASE WHEN @a = @b THEN 'PASS' ELSE 'FAIL' END);

SELECT @a = ROUND(ISNULL(SUM(Debit),0),2) FROM [KSVJ].dbo.VoucherEDetail WHERE CompanyId = @Old;
SELECT @b = ROUND(ISNULL(SUM(Debit),0),2) FROM dbo.Account_VoucherEDetail WHERE CompanyId = @New;
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Voucher lines total debit', @a, @b, CASE WHEN @a = @b THEN 'PASS' ELSE 'FAIL' END);

SELECT @a = ROUND(ISNULL(SUM(Credit),0),2) FROM [KSVJ].dbo.VoucherEDetail WHERE CompanyId = @Old;
SELECT @b = ROUND(ISNULL(SUM(Credit),0),2) FROM dbo.Account_VoucherEDetail WHERE CompanyId = @New;
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Voucher lines total credit', @a, @b, CASE WHEN @a = @b THEN 'PASS' ELSE 'FAIL' END);

SELECT @b = COUNT(*) FROM dbo.Account_VoucherEDetail d WHERE d.CompanyId = @New AND NOT EXISTS (SELECT 1 FROM dbo.Account_VoucherEMaster v WHERE v.VoucherId = d.VoucherId);
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Voucher lines without a header', 0, @b, CASE WHEN @b = 0 THEN 'PASS' ELSE 'FAIL' END);

SELECT @b = COUNT(*) FROM dbo.Account_VoucherEMaster v WHERE v.CompanyId = @New AND v.FiscalYearId IS NULL;
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Voucher headers without a fiscal year', 0, @b, CASE WHEN @b = 0 THEN 'PASS' ELSE 'FAIL' END);

SELECT @b = COUNT(*) FROM dbo.Account_VoucherEDetail d WHERE d.CompanyId = @New AND d.AccountIDNew IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM dbo.Account_IdMap m WHERE m.NewCompanyID = @New AND m.OldAccountID = d.xAccountId AND m.NewAccountID = d.AccountIDNew);
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Voucher lines whose previous id disagrees with the map', 0, @b, CASE WHEN @b = 0 THEN 'PASS' ELSE 'FAIL' END);

SELECT @b = COUNT(*) FROM dbo.Account_VoucherEMaster v WHERE v.CompanyId = @New AND v.AccountIDNew IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM dbo.Account_IdMap m WHERE m.NewCompanyID = @New AND m.OldAccountID = v.AccountId AND m.NewAccountID = v.AccountIDNew);
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Voucher headers whose previous id disagrees with the map', 0, @b, CASE WHEN @b = 0 THEN 'PASS' ELSE 'FAIL' END);

/* ---------------- transactions ---------------- */
SELECT @a = COUNT(*) FROM [KSVJ].dbo.Account_Transaction WHERE CompanyId = @Old;
SELECT @b = COUNT(*) FROM dbo.Account_Transaction WHERE CompanyId = @New;
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Transactions', @a, @b, CASE WHEN @a = @b THEN 'PASS' ELSE 'FAIL' END);

SELECT @a = ISNULL(SUM(Debit),0) FROM [KSVJ].dbo.Account_Transaction WHERE CompanyId = @Old;
SELECT @b = ISNULL(SUM(Debit),0) FROM dbo.Account_Transaction WHERE CompanyId = @New;
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Transactions total debit', @a, @b, CASE WHEN @a = @b THEN 'PASS' ELSE 'FAIL' END);

SELECT @a = ISNULL(SUM(Credit),0) FROM [KSVJ].dbo.Account_Transaction WHERE CompanyId = @Old;
SELECT @b = ISNULL(SUM(Credit),0) FROM dbo.Account_Transaction WHERE CompanyId = @New;
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Transactions total credit', @a, @b, CASE WHEN @a = @b THEN 'PASS' ELSE 'FAIL' END);

SELECT @b = COUNT(*) FROM dbo.Account_Transaction t WHERE t.CompanyId = @New AND t.FiscalYearId IS NULL;
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Transactions without a fiscal year', 0, @b, CASE WHEN @b = 0 THEN 'PASS' ELSE 'FAIL' END);

SELECT @b = COUNT(*) FROM dbo.Account_Transaction t WHERE t.CompanyId = @New AND t.VoucherId IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Account_VoucherEMaster v WHERE v.VoucherId = t.VoucherId);
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Transactions without a voucher header', 0, @b, CASE WHEN @b = 0 THEN 'PASS' ELSE 'FAIL' END);

SELECT @b = COUNT(*) FROM dbo.Account_Transaction t WHERE t.CompanyId = @New AND t.AccountIDNew IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM dbo.Account_IdMap m WHERE m.NewCompanyID = @New AND m.OldAccountID = t.AccountID AND m.NewAccountID = t.AccountIDNew);
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Transactions whose previous id disagrees with the map', 0, @b, CASE WHEN @b = 0 THEN 'PASS' ELSE 'FAIL' END);

SELECT @b = COUNT(*) FROM dbo.Account_Transaction t WHERE t.CompanyId = @New AND t.AccountIDNew IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM dbo.Account_Master1 a WHERE a.CompanyID = @New AND a.AccountID = t.AccountIDNew);
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Transactions posted to an account that does not exist', 0, @b, CASE WHEN @b = 0 THEN 'PASS' ELSE 'FAIL' END);

/* ---------------- every account: the same debit / credit total before and after ---------------- */
;WITH o AS
(
    SELECT m.NewAccountID AS Acc, SUM(t.Debit) AS Dr, SUM(t.Credit) AS Cr
    FROM [KSVJ].dbo.Account_Transaction t
    JOIN dbo.Account_IdMap m ON m.OldCompanyID = @Old AND m.OldAccountID = t.AccountIDNew COLLATE DATABASE_DEFAULT
    WHERE t.CompanyId = @Old
    GROUP BY m.NewAccountID
),
n AS
(
    SELECT AccountIDNew AS Acc, SUM(Debit) AS Dr, SUM(Credit) AS Cr
    FROM dbo.Account_Transaction WHERE CompanyId = @New AND AccountIDNew IS NOT NULL
    GROUP BY AccountIDNew
)
SELECT @b = COUNT(*)
FROM o FULL JOIN n ON n.Acc = o.Acc
WHERE o.Acc IS NULL OR n.Acc IS NULL OR ISNULL(o.Dr,0) <> ISNULL(n.Dr,0) OR ISNULL(o.Cr,0) <> ISNULL(n.Cr,0);
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Accounts whose debit / credit total changed (old vs new, through the map)', 0, @b, CASE WHEN @b = 0 THEN 'PASS' ELSE 'FAIL' END);

/* ---------------- yearly trial balance: every fiscal year and account, old (by date) vs new (by FiscalYearId) ---------------- */
;WITH o AS
(
    SELECT fm.NewFiscalYearId AS Fy, m.NewAccountID AS Acc, SUM(t.Debit) AS Dr, SUM(t.Credit) AS Cr
    FROM [KSVJ].dbo.Account_Transaction t
    JOIN [KSVJ].dbo.FiscalYear f
      ON f.CompanyID = CAST(@Old AS varchar(50))
     AND CAST(t.TransactionDate AS date) BETWEEN CAST(f.StartDate AS date) AND CAST(f.EndDate AS date)
    JOIN dbo.FiscalYear_IdMap fm ON fm.OldCompanyID = @Old AND fm.OldFiscalYearId = f.FiscalYearId
    JOIN dbo.Account_IdMap m ON m.OldCompanyID = @Old AND m.OldAccountID = t.AccountIDNew COLLATE DATABASE_DEFAULT
    WHERE t.CompanyId = @Old
    GROUP BY fm.NewFiscalYearId, m.NewAccountID
),
n AS
(
    SELECT t.FiscalYearId AS Fy, t.AccountIDNew AS Acc, SUM(t.Debit) AS Dr, SUM(t.Credit) AS Cr
    FROM dbo.Account_Transaction t
    WHERE t.CompanyId = @New AND t.AccountIDNew IS NOT NULL
      AND t.FiscalYearId IN (SELECT NewFiscalYearId FROM dbo.FiscalYear_IdMap WHERE NewCompanyID = @New)
    GROUP BY t.FiscalYearId, t.AccountIDNew
)
SELECT @b = COUNT(*)
FROM o FULL JOIN n ON n.Fy = o.Fy AND n.Acc = o.Acc
WHERE o.Acc IS NULL OR n.Acc IS NULL OR ISNULL(o.Dr,0) <> ISNULL(n.Dr,0) OR ISNULL(o.Cr,0) <> ISNULL(n.Cr,0);
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Yearly trial balance: fiscal year / account lines that differ (movement)', 0, @b, CASE WHEN @b = 0 THEN 'PASS' ELSE 'FAIL' END);

;WITH o AS
(
    SELECT fm.NewFiscalYearId AS Fy, m.NewAccountID AS Acc, SUM(ISNULL(b.Debit,0)) AS Dr, SUM(ISNULL(b.Credit,0)) AS Cr
    FROM [KSVJ].dbo.FiscalYearOB b
    JOIN dbo.FiscalYear_IdMap fm ON fm.OldCompanyID = @Old AND fm.OldFiscalYearId = b.FiscalYearId
    JOIN dbo.Account_IdMap m ON m.OldCompanyID = @Old AND m.OldAccountID = b.AccountID COLLATE DATABASE_DEFAULT
    WHERE b.CompanyID = @Old
    GROUP BY fm.NewFiscalYearId, m.NewAccountID
),
n AS
(
    SELECT FiscalYearId AS Fy, AccountID AS Acc, SUM(ISNULL(Debit,0)) AS Dr, SUM(ISNULL(Credit,0)) AS Cr
    FROM dbo.FiscalYearOB WHERE CompanyID = @New
    GROUP BY FiscalYearId, AccountID
)
SELECT @b = COUNT(*)
FROM o FULL JOIN n ON n.Fy = o.Fy AND n.Acc = o.Acc
WHERE o.Acc IS NULL OR n.Acc IS NULL OR ISNULL(o.Dr,0) <> ISNULL(n.Dr,0) OR ISNULL(o.Cr,0) <> ISNULL(n.Cr,0);
INSERT #r (CheckName, Expected, Actual, Result) VALUES ('Yearly opening balances: fiscal year / account lines that differ', 0, @b, CASE WHEN @b = 0 THEN 'PASS' ELSE 'FAIL' END);

/* ---------------- result ---------------- */
SELECT Seq, CheckName, Expected, Actual, Result FROM #r ORDER BY Seq;

SELECT CASE WHEN EXISTS (SELECT 1 FROM #r WHERE Result = 'FAIL') THEN 'FAIL - see the lines above' ELSE 'ALL CHECKS PASSED' END AS Overall,
       (SELECT COUNT(*) FROM #r WHERE Result = 'PASS') AS Passed,
       (SELECT COUNT(*) FROM #r WHERE Result = 'FAIL') AS Failed;

/* ---------------- a look at the cross reference ---------------- */
SELECT TOP 25
       m.OldAccountID AS PreviousId, m.NewAccountID AS NewId, m.IsHeadAccount,
       LEFT(m.AccountTitle, 40) AS Title,
       (SELECT COUNT(*) FROM dbo.Account_Transaction t WHERE t.CompanyId = @New AND t.AccountIDNew = m.NewAccountID) AS Transactions
FROM dbo.Account_IdMap m
WHERE m.NewCompanyID = @New AND m.IsHeadAccount = 'N'
ORDER BY Transactions DESC, m.NewAccountID;

SELECT 'ledger accounts moved up from a ledger' AS Note, OldAccountID, NewAccountID, OldParentID, NewParentID, IdRule
FROM dbo.Account_IdMap WHERE NewCompanyID = @New AND IdRule LIKE '%moved up%';

SELECT 'group accounts whose parent group does not exist (already so in the old data)' AS Note, a.AccountID, a.IsChildOf, LEFT(a.AccountTitle, 40) AS Title
FROM dbo.Account_Master1 a
WHERE a.CompanyID = @New AND a.IsChildOf IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.Account_Master1 p WHERE p.CompanyID = @New AND p.AccountID = a.IsChildOf);

SELECT Step, RunOn, RunBy, RowsCopied, Note FROM dbo.Migration_Log ORDER BY LogId;
GO
GO
