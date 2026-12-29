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
