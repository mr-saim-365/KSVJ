USE [KSVJClone];
GO
/* ==========================================================================
   PREVIEW - what will happen to the account ids and to everything that refers to them
   READ ONLY: this script changes nothing. It only reads [KSVJ] and [KSVJClone] and works in temporary tables.
   Run it any time (before or after the migration). Source database name: [KSVJ] (replace if the server uses another name).

   Result sets, in this order (each has a Section column):
     1  SUMMARY            what will be copied, how many accounts keep / change their id
     2  ACCOUNT MAP        every account: previous id, NEW id, parent, usage (transactions, voucher lines, opening balances, balance)
     3  THINGS TO LOOK AT  accounts that need a decision or an explanation
     4  REFERENCES         every table / column that holds an account id: how many values, how many have a new id, what happens
     5  MEMBER FEE ACCOUNTS  the account ids stored in the member fee table (cash / bank of the receipts) and their new ids
     6  FISCAL YEARS       per fiscal year: vouchers, transactions, movement, opening balances
   ========================================================================== */
SET NOCOUNT ON;

DECLARE @Old int = 12, @New int = 1;

IF OBJECT_ID('tempdb..#src')   IS NOT NULL DROP TABLE #src;
IF OBJECT_ID('tempdb..#newid') IS NOT NULL DROP TABLE #newid;
IF OBJECT_ID('tempdb..#map')   IS NOT NULL DROP TABLE #map;
IF OBJECT_ID('tempdb..#use')   IS NOT NULL DROP TABLE #use;
IF OBJECT_ID('tempdb..#ref')   IS NOT NULL DROP TABLE #ref;

/* ---------- the old accounts of company 12 ---------- */
SELECT
    a.AccountID     COLLATE DATABASE_DEFAULT AS AccountID,
    a.IsChildOf     COLLATE DATABASE_DEFAULT AS IsChildOf,
    a.AccountTitle  COLLATE DATABASE_DEFAULT AS AccountTitle,
    a.nature        COLLATE DATABASE_DEFAULT AS nature,
    a.IsHeadAccount COLLATE DATABASE_DEFAULT AS IsHeadAccount,
    a.IsActive      COLLATE DATABASE_DEFAULT AS IsActive,
    a.TotLevel,
    a.OpDebitBalance, a.OpCreditBalance,
    CAST(CASE WHEN a.IsHeadAccount = 'Y' THEN 0 ELSE 1 END AS bit) AS IsLedger
INTO #src
FROM [KSVJ].dbo.Account_Master1 a
WHERE a.CompanyID = @Old AND a.AccountID IS NOT NULL AND LEN(a.AccountID) > 0;

/* ---------- the new ids: the same rule as step 03 (ids are copied as they are) ---------- */
SELECT v.OldId,
CAST(v.OldId AS varchar(20)) AS NewId
INTO #newid
FROM (SELECT AccountID AS OldId FROM #src UNION SELECT IsChildOf FROM #src) v
WHERE v.OldId IS NOT NULL AND LEN(v.OldId) > 0;

SELECT s.AccountID AS OldId,
       n.NewId AS NewId,
       CASE WHEN s.IsLedger = 1 THEN 'Ledger' ELSE 'Group' END AS Kind,
       s.IsChildOf AS OldParent,
       np.NewId AS NewParent,
       s.TotLevel AS OldLevel,
       s.TotLevel AS NewLevel,
       s.AccountTitle, s.nature, s.IsActive, s.IsHeadAccount,
       CAST(0 AS int) AS MovedUp
INTO #map
FROM #src s
JOIN #newid n ON n.OldId = s.AccountID
LEFT JOIN #newid np ON np.OldId = s.IsChildOf;
/* ---------- how much each account is used (old data, company 12) ---------- */
SELECT m.OldId,
       ISNULL((SELECT COUNT(*) FROM [KSVJ].dbo.Account_Transaction t WHERE t.CompanyID = @Old AND t.AccountIDNew COLLATE DATABASE_DEFAULT = m.OldId), 0) AS Txns,
       ISNULL((SELECT SUM(t.Debit)  FROM [KSVJ].dbo.Account_Transaction t WHERE t.CompanyID = @Old AND t.AccountIDNew COLLATE DATABASE_DEFAULT = m.OldId), 0) AS Dr,
       ISNULL((SELECT SUM(t.Credit) FROM [KSVJ].dbo.Account_Transaction t WHERE t.CompanyID = @Old AND t.AccountIDNew COLLATE DATABASE_DEFAULT = m.OldId), 0) AS Cr,
       ISNULL((SELECT COUNT(*) FROM [KSVJ].dbo.VoucherEDetail d WHERE d.CompanyID = @Old AND d.AccountIDNew COLLATE DATABASE_DEFAULT = m.OldId), 0) AS VoucherLines,
       ISNULL((SELECT COUNT(*) FROM [KSVJ].dbo.FiscalYearOB o WHERE o.CompanyID = @Old AND o.AccountID COLLATE DATABASE_DEFAULT = m.OldId
                 AND (ISNULL(o.Debit,0) <> 0 OR ISNULL(o.Credit,0) <> 0)), 0) AS OBRows,
       ISNULL((SELECT COUNT(*) FROM [KSVJ].dbo.Account_Master1 c WHERE c.CompanyID = @Old AND c.IsChildOf COLLATE DATABASE_DEFAULT = m.OldId), 0) AS Children
INTO #use
FROM #map m;

/* ================================================================ 1 SUMMARY */
SELECT '1 SUMMARY' AS Section, Item, Value, Note FROM
(
    SELECT 1 AS Ord, 'Accounts in the old database (company 12)' AS Item, CAST((SELECT COUNT(*) FROM #src) AS varchar(30)) AS Value, '' AS Note
    UNION ALL SELECT 2, 'Group accounts', CAST((SELECT COUNT(*) FROM #map WHERE Kind = 'Group') AS varchar(30)), 'level 1-2 keep their id, levels 3+ get more digit'
    UNION ALL SELECT 3, 'Ledger accounts', CAST((SELECT COUNT(*) FROM #map WHERE Kind = 'Ledger') AS varchar(30)), 'ids copied as they are'
    UNION ALL SELECT 4, 'Accounts whose id changes', CAST((SELECT COUNT(*) FROM #map WHERE NewId <> OldId) AS varchar(30)), 'must be 0: no id changes'
    UNION ALL SELECT 5, 'New ids longer than the 14-character id column (must be 0)', CAST((SELECT COUNT(*) FROM #map WHERE LEN(NewId) > 14) AS varchar(30)), ''
    UNION ALL SELECT 6, 'Duplicate new ids (must be 0)', CAST((SELECT COUNT(*) FROM (SELECT NewId FROM #map GROUP BY NewId HAVING COUNT(*) > 1) d) AS varchar(30)), ''
    UNION ALL SELECT 7, 'Fiscal years to copy', CAST((SELECT COUNT(*) FROM [KSVJ].dbo.FiscalYear WHERE CompanyID = CAST(@Old AS varchar(50))) AS varchar(30)), 'ids kept'
    UNION ALL SELECT 8, 'Earlier fiscal year(s) that will be added',
              CAST(CASE WHEN (SELECT MIN(d) FROM (SELECT MIN(v.VoucherDate) d FROM [KSVJ].dbo.VoucherEMaster v WHERE v.CompanyId = @Old UNION ALL SELECT MIN(t.TransactionDate) FROM [KSVJ].dbo.Account_Transaction t WHERE t.CompanyId = @Old) x)
                             < (SELECT MIN(StartDate) FROM [KSVJ].dbo.FiscalYear WHERE CompanyID = CAST(@Old AS varchar(50))) THEN 1 ELSE 0 END AS varchar(30)),
              'vouchers dated before the first fiscal year'
    UNION ALL SELECT 9,  'Opening balance rows to copy', CAST((SELECT COUNT(*) FROM [KSVJ].dbo.FiscalYearOB WHERE CompanyID = @Old) AS varchar(30)), ''
    UNION ALL SELECT 10, 'Voucher headers to copy', CAST((SELECT COUNT(*) FROM [KSVJ].dbo.VoucherEMaster WHERE CompanyId = @Old) AS varchar(30)), ''
    UNION ALL SELECT 11, 'Voucher lines to copy', CAST((SELECT COUNT(*) FROM [KSVJ].dbo.VoucherEDetail WHERE CompanyId = @Old) AS varchar(30)), ''
    UNION ALL SELECT 12, 'Transactions to copy', CAST((SELECT COUNT(*) FROM [KSVJ].dbo.Account_Transaction WHERE CompanyId = @Old) AS varchar(30)), ''
    UNION ALL SELECT 13, 'KSVJClone today: accounts of company 1 (must be 0 before the migration)', CAST((SELECT COUNT(*) FROM dbo.Account_Master1 WHERE CompanyID = @New) AS varchar(30)), 'step 03 refuses to run if it is not 0'
    UNION ALL SELECT 14, 'KSVJClone today: transactions of company 1 (must be 0 before the migration)', CAST((SELECT COUNT(*) FROM dbo.Account_Transaction WHERE CompanyId = @New) AS varchar(30)), 'step 06 refuses to run if it is not 0'
    UNION ALL SELECT 15, 'KSVJClone today: fiscal years of company 1 (must be 0 before the migration)', CAST((SELECT COUNT(*) FROM dbo.FiscalYear WHERE CompanyID = CAST(@New AS varchar(50))) AS varchar(30)), 'step 02 refuses to run if it is not 0'
    UNION ALL SELECT 16, 'KSVJClone today: voucher headers (all companies, must be 0)', CAST((SELECT COUNT(*) FROM dbo.Account_VoucherEMaster) AS varchar(30)), 'step 05 refuses to run if company 1 has rows'
    UNION ALL SELECT 17, 'KSVJClone today: voucher lines (all companies, must be 0)', CAST((SELECT COUNT(*) FROM dbo.Account_VoucherEDetail) AS varchar(30)), ''
    UNION ALL SELECT 18, 'KSVJClone today: opening balance rows (all companies, must be 0)', CAST((SELECT COUNT(*) FROM dbo.FiscalYearOB) AS varchar(30)), 'step 04 refuses to run if company 1 has rows'
    UNION ALL SELECT 19, 'KSVJClone today: accounts / transactions / fiscal years (all companies, must be 0)', CAST((SELECT COUNT(*) FROM dbo.Account_Master1) AS varchar(30)) + ' / ' + CAST((SELECT COUNT(*) FROM dbo.Account_Transaction) AS varchar(30)) + ' / ' + CAST((SELECT COUNT(*) FROM dbo.FiscalYear) AS varchar(30)), 'if not 0: run 99_rollback.sql (deletes company 1 rows only)'
) s
ORDER BY Ord;

/* ================================================================ 2 ACCOUNT MAP */
SELECT '2 ACCOUNT MAP' AS Section,
       m.OldId AS PreviousId, m.NewId AS NewId, m.Kind,
       m.OldParent AS PreviousParent, m.NewParent,
       m.OldLevel AS PreviousLevel, m.NewLevel,
       LEFT(m.AccountTitle, 45) AS Title, m.nature AS Nature, m.IsActive AS Active,
       u.Txns AS Transactions, u.VoucherLines, u.OBRows AS OpeningBalanceRows,
       u.Dr - u.Cr AS Balance_DrMinusCr,
       CASE WHEN m.MovedUp = 1 THEN 'moved up to group ' + m.NewParent ELSE '' END AS Note
FROM #map m JOIN #use u ON u.OldId = m.OldId
ORDER BY m.OldId;

/* ================================================================ 3 THINGS TO LOOK AT */
SELECT '3 THINGS TO LOOK AT' AS Section, Issue, PreviousId, NewId, Title, Detail FROM
(
    SELECT 'Ledger moved up to another parent group' AS Issue, m.OldId AS PreviousId, m.NewId, LEFT(m.AccountTitle,45) AS Title,
           'was under ' + ISNULL(m.OldParent,'-') + ', will be under ' + ISNULL(m.NewParent,'-') AS Detail
    FROM #map m WHERE m.MovedUp = 1
    UNION ALL
    SELECT 'Group whose parent group does not exist', m.OldId, m.NewId, LEFT(m.AccountTitle,45),
           'parent ' + m.OldParent + ' is missing (also in the old data); copied as it is'
    FROM #map m WHERE m.Kind = 'Group' AND m.OldParent IS NOT NULL AND NOT EXISTS (SELECT 1 FROM #map p WHERE p.OldId = m.OldParent)
    UNION ALL
    SELECT 'Posting made to a GROUP account', m.OldId, m.NewId, LEFT(m.AccountTitle,45),
           CAST(u.Txns AS varchar(20)) + ' transactions, group accounts are not meant for posting'
    FROM #map m JOIN #use u ON u.OldId = m.OldId WHERE m.Kind = 'Group' AND u.Txns > 0
    UNION ALL
    SELECT 'Inactive account that has transactions', m.OldId, m.NewId, LEFT(m.AccountTitle,45),
           CAST(u.Txns AS varchar(20)) + ' transactions'
    FROM #map m JOIN #use u ON u.OldId = m.OldId WHERE m.IsActive = 'N' AND u.Txns > 0
    UNION ALL
    SELECT 'Ledger with no transactions and no opening balance', m.OldId, m.NewId, LEFT(m.AccountTitle,45),
           CASE WHEN m.IsActive = 'Y' THEN 'active, never used' ELSE 'inactive, never used' END
    FROM #map m JOIN #use u ON u.OldId = m.OldId WHERE m.Kind = 'Ledger' AND u.Txns = 0 AND u.OBRows = 0
    UNION ALL
    SELECT 'Same title used by more than one ledger', m.OldId, m.NewId, LEFT(m.AccountTitle,45),
           CAST((SELECT COUNT(*) FROM #map x WHERE x.Kind = 'Ledger' AND x.AccountTitle = m.AccountTitle) AS varchar(10)) + ' ledgers with this title'
    FROM #map m WHERE m.Kind = 'Ledger' AND (SELECT COUNT(*) FROM #map x WHERE x.Kind = 'Ledger' AND x.AccountTitle = m.AccountTitle) > 1
    UNION ALL
    SELECT 'Transaction posted to an id that is not in the chart of accounts', t.AccountIDNew COLLATE DATABASE_DEFAULT, NULL, NULL,
           CAST(COUNT(*) AS varchar(20)) + ' transactions'
    FROM [KSVJ].dbo.Account_Transaction t
    WHERE t.CompanyID = @Old AND t.AccountIDNew IS NOT NULL
      AND NOT EXISTS (SELECT 1 FROM #map m WHERE m.OldId = t.AccountIDNew COLLATE DATABASE_DEFAULT)
    GROUP BY t.AccountIDNew
) x
ORDER BY Issue, PreviousId;

/* ================================================================ 4 REFERENCES */
CREATE TABLE #ref (Ord int IDENTITY(1,1), Location varchar(90), RowsWithValue int, DistinctIds int, FoundInMap int, NotInMap int, WhatHappens varchar(220));

-- old database: tables copied by the migration (company 12) and translated
INSERT #ref (Location, RowsWithValue, DistinctIds, FoundInMap, NotInMap, WhatHappens)
SELECT 'KSVJ.Account_Transaction.AccountIDNew', COUNT(*), COUNT(DISTINCT t.AccountIDNew),
       COUNT(DISTINCT CASE WHEN m.OldId IS NOT NULL THEN t.AccountIDNew END), COUNT(DISTINCT CASE WHEN m.OldId IS NULL THEN t.AccountIDNew END),
       'copied; AccountIDNew = NEW id, AccountID = previous id'
FROM [KSVJ].dbo.Account_Transaction t LEFT JOIN #map m ON m.OldId = t.AccountIDNew COLLATE DATABASE_DEFAULT
WHERE t.CompanyID = @Old AND t.AccountIDNew IS NOT NULL;

INSERT #ref (Location, RowsWithValue, DistinctIds, FoundInMap, NotInMap, WhatHappens)
SELECT 'KSVJ.Account_Transaction.ContraAccountId', COUNT(*), COUNT(DISTINCT t.ContraAccountId),
       COUNT(DISTINCT CASE WHEN m.OldId IS NOT NULL THEN t.ContraAccountId END), COUNT(DISTINCT CASE WHEN m.OldId IS NULL THEN t.ContraAccountId END),
       'copied and translated to the new id'
FROM [KSVJ].dbo.Account_Transaction t LEFT JOIN #map m ON m.OldId = t.ContraAccountId COLLATE DATABASE_DEFAULT
WHERE t.CompanyID = @Old AND NULLIF(t.ContraAccountId, '') IS NOT NULL;

INSERT #ref (Location, RowsWithValue, DistinctIds, FoundInMap, NotInMap, WhatHappens)
SELECT 'KSVJ.Account_Transaction.AccuntIdSecond', COUNT(*), COUNT(DISTINCT t.AccuntIdSecond),
       COUNT(DISTINCT CASE WHEN m.OldId IS NOT NULL THEN t.AccuntIdSecond END), COUNT(DISTINCT CASE WHEN m.OldId IS NULL THEN t.AccuntIdSecond END),
       'copied and translated to the new id'
FROM [KSVJ].dbo.Account_Transaction t LEFT JOIN #map m ON m.OldId = t.AccuntIdSecond COLLATE DATABASE_DEFAULT
WHERE t.CompanyID = @Old AND NULLIF(t.AccuntIdSecond, '') IS NOT NULL;

INSERT #ref (Location, RowsWithValue, DistinctIds, FoundInMap, NotInMap, WhatHappens)
SELECT 'KSVJ.VoucherEMaster.AccountIDNew', COUNT(*), COUNT(DISTINCT v.AccountIDNew),
       COUNT(DISTINCT CASE WHEN m.OldId IS NOT NULL THEN v.AccountIDNew END), COUNT(DISTINCT CASE WHEN m.OldId IS NULL THEN v.AccountIDNew END),
       'copied; AccountIDNew = NEW id, AccountId = previous id'
FROM [KSVJ].dbo.VoucherEMaster v LEFT JOIN #map m ON m.OldId = v.AccountIDNew COLLATE DATABASE_DEFAULT
WHERE v.CompanyId = @Old AND NULLIF(v.AccountIDNew, '') IS NOT NULL;

INSERT #ref (Location, RowsWithValue, DistinctIds, FoundInMap, NotInMap, WhatHappens)
SELECT 'KSVJ.VoucherEMaster.SalesTaxAcc / WHTAcc', COUNT(*), 0, 0, 0,
       CASE WHEN COUNT(*) = 0 THEN 'empty: nothing to translate' ELSE 'NOT EMPTY: step 05 stops, these would need translating' END
FROM [KSVJ].dbo.VoucherEMaster v
WHERE v.CompanyId = @Old AND (NULLIF(v.SalesTaxAcc, '') IS NOT NULL OR NULLIF(v.WHTAcc, '') IS NOT NULL);

INSERT #ref (Location, RowsWithValue, DistinctIds, FoundInMap, NotInMap, WhatHappens)
SELECT 'KSVJ.VoucherEDetail.AccountIDNew', COUNT(*), COUNT(DISTINCT d.AccountIDNew),
       COUNT(DISTINCT CASE WHEN m.OldId IS NOT NULL THEN d.AccountIDNew END), COUNT(DISTINCT CASE WHEN m.OldId IS NULL THEN d.AccountIDNew END),
       'copied; AccountIDNew = NEW id, xAccountId = previous id'
FROM [KSVJ].dbo.VoucherEDetail d LEFT JOIN #map m ON m.OldId = d.AccountIDNew COLLATE DATABASE_DEFAULT
WHERE d.CompanyId = @Old AND NULLIF(d.AccountIDNew, '') IS NOT NULL;

INSERT #ref (Location, RowsWithValue, DistinctIds, FoundInMap, NotInMap, WhatHappens)
SELECT 'KSVJ.VoucherEDetail.AccountIDSecond', COUNT(*), COUNT(DISTINCT d.AccountIDSecond),
       COUNT(DISTINCT CASE WHEN m.OldId IS NOT NULL THEN d.AccountIDSecond END), COUNT(DISTINCT CASE WHEN m.OldId IS NULL THEN d.AccountIDSecond END),
       'copied to ContraAccountId and translated'
FROM [KSVJ].dbo.VoucherEDetail d LEFT JOIN #map m ON m.OldId = d.AccountIDSecond COLLATE DATABASE_DEFAULT
WHERE d.CompanyId = @Old AND NULLIF(d.AccountIDSecond, '') IS NOT NULL;

INSERT #ref (Location, RowsWithValue, DistinctIds, FoundInMap, NotInMap, WhatHappens)
SELECT 'KSVJ.FiscalYearOB.AccountID', COUNT(*), COUNT(DISTINCT o.AccountID),
       COUNT(DISTINCT CASE WHEN m.OldId IS NOT NULL THEN o.AccountID END), COUNT(DISTINCT CASE WHEN m.OldId IS NULL THEN o.AccountID END),
       'copied; AccountID = NEW id, PreviousAccountID = previous id'
FROM [KSVJ].dbo.FiscalYearOB o LEFT JOIN #map m ON m.OldId = o.AccountID COLLATE DATABASE_DEFAULT
WHERE o.CompanyID = @Old;

INSERT #ref (Location, RowsWithValue, DistinctIds, FoundInMap, NotInMap, WhatHappens)
SELECT 'KSVJ.Account_Master1.IsChildOf (parent links)', COUNT(*), COUNT(DISTINCT a.IsChildOf),
       COUNT(DISTINCT CASE WHEN m.OldId IS NOT NULL THEN a.IsChildOf END), COUNT(DISTINCT CASE WHEN m.OldId IS NULL THEN a.IsChildOf END),
       'copied; parent group ids are kept (groups keep their ids); IsChildOf1 = previous parent'
FROM [KSVJ].dbo.Account_Master1 a LEFT JOIN #map m ON m.OldId = a.IsChildOf COLLATE DATABASE_DEFAULT
WHERE a.CompanyID = @Old AND a.IsChildOf IS NOT NULL;

-- new database: data that already lives in KSVJClone and points at accounts (NOT touched by steps 01 to 08)
INSERT #ref (Location, RowsWithValue, DistinctIds, FoundInMap, NotInMap, WhatHappens)
SELECT 'KSVJClone.tb_member_monthly_fee.AccountID (receipt: cash / bank account)', COUNT(*), COUNT(DISTINCT f.AccountID),
       COUNT(DISTINCT CASE WHEN m.OldId IS NOT NULL THEN f.AccountID END), COUNT(DISTINCT CASE WHEN m.OldId IS NULL THEN f.AccountID END),
       'holds PREVIOUS short ids today. After the migration they must be translated: see step 10 (10_member_fee_account_ids.sql)'
FROM dbo.tb_member_monthly_fee f LEFT JOIN #map m ON m.OldId = f.AccountID COLLATE DATABASE_DEFAULT
WHERE NULLIF(f.AccountID, '') IS NOT NULL;

INSERT #ref (Location, RowsWithValue, DistinctIds, FoundInMap, NotInMap, WhatHappens)
SELECT 'KSVJClone.tb_member_education_support_payment.AccountID', COUNT(*), COUNT(DISTINCT p.AccountID),
       COUNT(DISTINCT CASE WHEN m.OldId IS NOT NULL THEN p.AccountID END), COUNT(DISTINCT CASE WHEN m.OldId IS NULL THEN p.AccountID END),
       CASE WHEN COUNT(*) = 0 THEN 'empty: nothing to translate' ELSE 'holds previous ids: must be translated (like the member fee table)' END
FROM dbo.tb_member_education_support_payment p LEFT JOIN #map m ON m.OldId = p.AccountID COLLATE DATABASE_DEFAULT
WHERE NULLIF(p.AccountID, '') IS NOT NULL;

INSERT #ref (Location, RowsWithValue, DistinctIds, FoundInMap, NotInMap, WhatHappens)
SELECT 'KSVJClone.User_mst.AccountAccess', COUNT(*), 0, 0, 0,
       CASE WHEN COUNT(*) = 0 THEN 'empty: nothing to translate' ELSE 'has values: check whether they are account ids' END
FROM dbo.User_mst WHERE NULLIF(AccountAccess, '') IS NOT NULL;

INSERT #ref (Location, RowsWithValue, DistinctIds, FoundInMap, NotInMap, WhatHappens)
SELECT 'KSVJClone.Customers / Suppliers (account columns)',
       (SELECT COUNT(*) FROM dbo.Customers) + (SELECT COUNT(*) FROM dbo.Suppliers), 0, 0, 0,
       CASE WHEN (SELECT COUNT(*) FROM dbo.Customers) + (SELECT COUNT(*) FROM dbo.Suppliers) = 0 THEN 'tables are empty: nothing to translate' ELSE 'has rows: their account columns must be translated' END;

INSERT #ref (Location, RowsWithValue, DistinctIds, FoundInMap, NotInMap, WhatHappens)
SELECT 'KSVJClone.Account_BankProfile / FixedAsset_Category / App_Ledger_Email_Recipient',
       (SELECT COUNT(*) FROM dbo.Account_BankProfile) + (SELECT COUNT(*) FROM dbo.FixedAsset_Category) + (SELECT COUNT(*) FROM dbo.App_Ledger_Email_Recipient), 0, 0, 0,
       CASE WHEN (SELECT COUNT(*) FROM dbo.Account_BankProfile) + (SELECT COUNT(*) FROM dbo.FixedAsset_Category) + (SELECT COUNT(*) FROM dbo.App_Ledger_Email_Recipient) = 0
            THEN 'tables are empty: nothing to translate' ELSE 'has rows: their account columns must be translated' END;

SELECT '4 REFERENCES' AS Section, Location, RowsWithValue, DistinctIds, FoundInMap AS IdsWithANewId, NotInMap AS IdsNotInChart, WhatHappens
FROM #ref ORDER BY Ord;

/* ================================================================ 5 MEMBER FEE ACCOUNTS */
SELECT '5 MEMBER FEE ACCOUNTS' AS Section,
       f.AccountID AS IdStoredToday, ISNULL(m.NewId, '(not in the chart of accounts)') AS NewIdAfterTranslation,
       LEFT(ISNULL(m.AccountTitle, ''), 45) AS Title, COUNT(*) AS FeeRows, SUM(f.Credit) AS TotalCredit
FROM dbo.tb_member_monthly_fee f LEFT JOIN #map m ON m.OldId = f.AccountID COLLATE DATABASE_DEFAULT
WHERE NULLIF(f.AccountID, '') IS NOT NULL
GROUP BY f.AccountID, m.NewId, m.AccountTitle
ORDER BY COUNT(*) DESC;

/* ================================================================ 6 FISCAL YEARS */
SELECT '6 FISCAL YEARS' AS Section, f.YearName,
       (SELECT COUNT(*) FROM [KSVJ].dbo.VoucherEMaster v WHERE v.CompanyId = @Old AND CAST(v.VoucherDate AS date) BETWEEN CAST(f.StartDate AS date) AND CAST(f.EndDate AS date)) AS Vouchers,
       (SELECT COUNT(*) FROM [KSVJ].dbo.Account_Transaction t WHERE t.CompanyID = @Old AND CAST(t.TransactionDate AS date) BETWEEN CAST(f.StartDate AS date) AND CAST(f.EndDate AS date)) AS Transactions,
       (SELECT ISNULL(SUM(t.Debit),0)  FROM [KSVJ].dbo.Account_Transaction t WHERE t.CompanyID = @Old AND CAST(t.TransactionDate AS date) BETWEEN CAST(f.StartDate AS date) AND CAST(f.EndDate AS date)) AS MovementDebit,
       (SELECT ISNULL(SUM(t.Credit),0) FROM [KSVJ].dbo.Account_Transaction t WHERE t.CompanyID = @Old AND CAST(t.TransactionDate AS date) BETWEEN CAST(f.StartDate AS date) AND CAST(f.EndDate AS date)) AS MovementCredit,
       (SELECT ISNULL(SUM(o.Debit),0)  FROM [KSVJ].dbo.FiscalYearOB o WHERE o.CompanyID = @Old AND o.FiscalYearId = f.FiscalYearId) AS OpeningDebit,
       (SELECT ISNULL(SUM(o.Credit),0) FROM [KSVJ].dbo.FiscalYearOB o WHERE o.CompanyID = @Old AND o.FiscalYearId = f.FiscalYearId) AS OpeningCredit,
       (SELECT ISNULL(SUM(o.Debit),0) - ISNULL(SUM(o.Credit),0) FROM [KSVJ].dbo.FiscalYearOB o WHERE o.CompanyID = @Old AND o.FiscalYearId = f.FiscalYearId) AS OpeningDifference
FROM [KSVJ].dbo.FiscalYear f
WHERE f.CompanyID = CAST(@Old AS varchar(50))
ORDER BY f.StartDate;

DROP TABLE #src, #newid, #map, #use, #ref;
GO


