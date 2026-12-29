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
