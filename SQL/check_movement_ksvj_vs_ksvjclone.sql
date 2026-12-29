/* ==========================================================================
   CHECK (read only) - every movement of the old KSVJ database against KSVJClone
   Changes nothing. Run in SSMS on the server where both databases are (any database selected).
   Database names: [KSVJ] (company 12)  and  [KSVJClone] (company 1) - change the two names below if they differ.

   What is compared, all through the ids that are kept (account ids are the same in both databases):
     1. every transaction row (same AccountTransactionId): account, debit, credit, date, voucher, voucher line, narration, cheque
     2. every fiscal year x account: total debit and total credit
     3. every voucher: number of lines, total debit, total credit
     4. every month: total debit and total credit
     5. every voucher header and voucher line (same ids): amounts, account, date
   Result 1 = a summary: every line must show 0 differences.  Result 2 and 3 list the differing rows (empty = good).
   Rows entered in KSVJClone after the copy was made (only in KSVJClone) are shown separately: they are not errors.
   ========================================================================== */
SET NOCOUNT ON;

DECLARE @Old int = 12, @New int = 1;

IF OBJECT_ID('tempdb..#o') IS NOT NULL DROP TABLE #o;
IF OBJECT_ID('tempdb..#n') IS NOT NULL DROP TABLE #n;
IF OBJECT_ID('tempdb..#r') IS NOT NULL DROP TABLE #r;
IF OBJECT_ID('tempdb..#d') IS NOT NULL DROP TABLE #d;

SELECT t.AccountTransactionId AS Id, t.AccountIDNew AS Acc, CAST(ISNULL(t.Debit, 0) AS decimal(30,4)) AS Dr, CAST(ISNULL(t.Credit, 0) AS decimal(30,4)) AS Cr,
       t.TransactionDate AS Dt, t.VoucherId AS Vid, t.VoucherDetailId AS Vdid, ISNULL(CONVERT(nvarchar(4000), t.Narration), '') AS Nar, ISNULL(CONVERT(nvarchar(100), t.ChequeNo), '') AS Chq
INTO #o FROM [KSVJ].dbo.Account_Transaction t WHERE t.CompanyId = @Old;

SELECT t.AccountTransactionId AS Id, t.AccountIDNew AS Acc, CAST(ISNULL(t.Debit, 0) AS decimal(30,4)) AS Dr, CAST(ISNULL(t.Credit, 0) AS decimal(30,4)) AS Cr,
       t.TransactionDate AS Dt, t.VoucherId AS Vid, t.VoucherDetailId AS Vdid, ISNULL(CONVERT(nvarchar(4000), t.Narration), '') AS Nar, ISNULL(CONVERT(nvarchar(100), t.ChequeNo), '') AS Chq, t.FiscalYearId AS Fy
INTO #n FROM [KSVJClone].dbo.Account_Transaction t WHERE t.CompanyId = @New;

CREATE TABLE #r (Seq int IDENTITY(1,1), CheckName nvarchar(200), OldValue decimal(30,2), NewValue decimal(30,2), Differences int, Result varchar(10));

/* ---- 1. transaction rows ---- */
INSERT #r (CheckName, OldValue, NewValue, Differences, Result)
SELECT 'Transactions: rows in KSVJ / in KSVJClone (same id)', (SELECT COUNT(*) FROM #o), (SELECT COUNT(*) FROM #n),
       (SELECT COUNT(*) FROM #o o WHERE NOT EXISTS (SELECT 1 FROM #n n WHERE n.Id = o.Id)), NULL;
UPDATE #r SET Result = CASE WHEN Differences = 0 THEN 'PASS' ELSE 'FAIL' END WHERE Seq = 1;

INSERT #r (CheckName, OldValue, NewValue, Differences, Result)
SELECT 'Transactions only in KSVJClone (entered after the copy - not an error)', NULL, (SELECT COUNT(*) FROM #n n WHERE NOT EXISTS (SELECT 1 FROM #o o WHERE o.Id = n.Id)),
       (SELECT COUNT(*) FROM #n n WHERE NOT EXISTS (SELECT 1 FROM #o o WHERE o.Id = n.Id)), 'INFO';

INSERT #r (CheckName, OldValue, NewValue, Differences, Result)
SELECT 'Transactions with a different account', NULL, NULL, COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END FROM #o o JOIN #n n ON n.Id = o.Id WHERE ISNULL(o.Acc, '') <> ISNULL(n.Acc, '');
INSERT #r (CheckName, OldValue, NewValue, Differences, Result)
SELECT 'Transactions with a different debit', NULL, NULL, COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END FROM #o o JOIN #n n ON n.Id = o.Id WHERE o.Dr <> n.Dr;
INSERT #r (CheckName, OldValue, NewValue, Differences, Result)
SELECT 'Transactions with a different credit', NULL, NULL, COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END FROM #o o JOIN #n n ON n.Id = o.Id WHERE o.Cr <> n.Cr;
INSERT #r (CheckName, OldValue, NewValue, Differences, Result)
SELECT 'Transactions with a different date', NULL, NULL, COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END FROM #o o JOIN #n n ON n.Id = o.Id WHERE ISNULL(o.Dt, '19000101') <> ISNULL(n.Dt, '19000101');
INSERT #r (CheckName, OldValue, NewValue, Differences, Result)
SELECT 'Transactions with a different voucher / voucher line', NULL, NULL, COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END FROM #o o JOIN #n n ON n.Id = o.Id WHERE ISNULL(o.Vid, -1) <> ISNULL(n.Vid, -1) OR ISNULL(o.Vdid, -1) <> ISNULL(n.Vdid, -1);
INSERT #r (CheckName, OldValue, NewValue, Differences, Result)
SELECT 'Transactions with a different narration / cheque no', NULL, NULL, COUNT(*), CASE WHEN COUNT(*) = 0 THEN 'PASS' ELSE 'FAIL' END FROM #o o JOIN #n n ON n.Id = o.Id WHERE o.Nar <> n.Nar OR o.Chq <> n.Chq;

/* ---- 2. fiscal year x account ---- */
SELECT f.FiscalYearId, f.YearName, f.StartDate, f.EndDate INTO #fy FROM [KSVJClone].dbo.FiscalYear f WHERE f.CompanyID = CAST(@New AS varchar(50));

SELECT y.YearName, x.Acc, SUM(x.Dr) AS Dr, SUM(x.Cr) AS Cr
INTO #oy
FROM #o x JOIN #fy y ON x.Dt >= y.StartDate AND x.Dt < DATEADD(DAY, 1, y.EndDate)
GROUP BY y.YearName, x.Acc;

SELECT y.YearName, x.Acc, SUM(x.Dr) AS Dr, SUM(x.Cr) AS Cr
INTO #ny
FROM #n x JOIN #fy y ON y.FiscalYearId = x.Fy
WHERE x.Id IN (SELECT Id FROM #o)              -- only rows that exist in both
GROUP BY y.YearName, x.Acc;

INSERT #r (CheckName, OldValue, NewValue, Differences, Result)
SELECT 'Fiscal year x account: lines that differ (debit / credit movement)', (SELECT COUNT(*) FROM #oy), (SELECT COUNT(*) FROM #ny),
       (SELECT COUNT(*) FROM #oy o FULL JOIN #ny n ON n.YearName = o.YearName AND n.Acc = o.Acc
        WHERE o.Acc IS NULL OR n.Acc IS NULL OR o.Dr <> n.Dr OR o.Cr <> n.Cr), NULL;
UPDATE #r SET Result = CASE WHEN Differences = 0 THEN 'PASS' ELSE 'FAIL' END WHERE CheckName LIKE 'Fiscal year x account%';

/* ---- 3. vouchers ---- */
SELECT Vid, COUNT(*) AS Lines, SUM(Dr) AS Dr, SUM(Cr) AS Cr INTO #ov FROM #o GROUP BY Vid;
SELECT Vid, COUNT(*) AS Lines, SUM(Dr) AS Dr, SUM(Cr) AS Cr INTO #nv FROM #n WHERE Id IN (SELECT Id FROM #o) GROUP BY Vid;
INSERT #r (CheckName, OldValue, NewValue, Differences, Result)
SELECT 'Vouchers: differ in lines / debit / credit', (SELECT COUNT(*) FROM #ov), (SELECT COUNT(*) FROM #nv),
       (SELECT COUNT(*) FROM #ov o FULL JOIN #nv n ON n.Vid = o.Vid WHERE o.Vid IS NULL OR n.Vid IS NULL OR o.Lines <> n.Lines OR o.Dr <> n.Dr OR o.Cr <> n.Cr), NULL;
UPDATE #r SET Result = CASE WHEN Differences = 0 THEN 'PASS' ELSE 'FAIL' END WHERE CheckName LIKE 'Vouchers: differ%';

/* ---- 4. months ---- */
SELECT CONVERT(char(7), Dt, 120) AS Mth, SUM(Dr) AS Dr, SUM(Cr) AS Cr, COUNT(*) AS N INTO #om FROM #o GROUP BY CONVERT(char(7), Dt, 120);
SELECT CONVERT(char(7), Dt, 120) AS Mth, SUM(Dr) AS Dr, SUM(Cr) AS Cr, COUNT(*) AS N INTO #nm FROM #n WHERE Id IN (SELECT Id FROM #o) GROUP BY CONVERT(char(7), Dt, 120);
INSERT #r (CheckName, OldValue, NewValue, Differences, Result)
SELECT 'Months: differ in rows / debit / credit', (SELECT COUNT(*) FROM #om), (SELECT COUNT(*) FROM #nm),
       (SELECT COUNT(*) FROM #om o FULL JOIN #nm n ON n.Mth = o.Mth WHERE o.Mth IS NULL OR n.Mth IS NULL OR o.N <> n.N OR o.Dr <> n.Dr OR o.Cr <> n.Cr), NULL;
UPDATE #r SET Result = CASE WHEN Differences = 0 THEN 'PASS' ELSE 'FAIL' END WHERE CheckName LIKE 'Months: differ%';

/* ---- 5. voucher headers and lines ---- */
INSERT #r (CheckName, OldValue, NewValue, Differences, Result)
SELECT 'Voucher headers: rows / missing in KSVJClone', (SELECT COUNT(*) FROM [KSVJ].dbo.VoucherEMaster WHERE CompanyId = @Old), (SELECT COUNT(*) FROM [KSVJClone].dbo.Account_VoucherEMaster WHERE CompanyId = @New),
       (SELECT COUNT(*) FROM [KSVJ].dbo.VoucherEMaster o WHERE o.CompanyId = @Old AND NOT EXISTS (SELECT 1 FROM [KSVJClone].dbo.Account_VoucherEMaster n WHERE n.VoucherId = o.VoucherId)), NULL;
UPDATE #r SET Result = CASE WHEN Differences = 0 THEN 'PASS' ELSE 'FAIL' END WHERE CheckName LIKE 'Voucher headers%';

INSERT #r (CheckName, OldValue, NewValue, Differences, Result)
SELECT 'Voucher lines: rows / lines that differ (id, voucher, account, debit, credit)',
       (SELECT COUNT(*) FROM [KSVJ].dbo.VoucherEDetail d WHERE EXISTS (SELECT 1 FROM [KSVJ].dbo.VoucherEMaster v WHERE v.VoucherId = d.VoucherId AND v.CompanyId = @Old)),
       (SELECT COUNT(*) FROM [KSVJClone].dbo.Account_VoucherEDetail WHERE CompanyId = @New),
       (SELECT COUNT(*) FROM [KSVJ].dbo.VoucherEDetail o
        WHERE EXISTS (SELECT 1 FROM [KSVJ].dbo.VoucherEMaster v WHERE v.VoucherId = o.VoucherId AND v.CompanyId = @Old)
          AND NOT EXISTS (SELECT 1 FROM [KSVJClone].dbo.Account_VoucherEDetail n
                          WHERE n.VoucherDetailId = o.VoucherDetailId AND n.VoucherId = o.VoucherId AND ISNULL(n.AccountIdNew, '') = ISNULL(o.AccountIdNew, '')
                            AND ISNULL(n.Debit, 0) = ISNULL(o.Debit, 0) AND ISNULL(n.Credit, 0) = ISNULL(o.Credit, 0))), NULL;
UPDATE #r SET Result = CASE WHEN Differences = 0 THEN 'PASS' ELSE 'FAIL' END WHERE CheckName LIKE 'Voucher lines%';

/* ---- totals ---- */
INSERT #r (CheckName, OldValue, NewValue, Differences, Result)
SELECT 'Total debit of the transactions that exist in both', (SELECT SUM(Dr) FROM #o), (SELECT SUM(Dr) FROM #n WHERE Id IN (SELECT Id FROM #o)), NULL, NULL;
INSERT #r (CheckName, OldValue, NewValue, Differences, Result)
SELECT 'Total credit of the transactions that exist in both', (SELECT SUM(Cr) FROM #o), (SELECT SUM(Cr) FROM #n WHERE Id IN (SELECT Id FROM #o)), NULL, NULL;
UPDATE #r SET Differences = CASE WHEN OldValue = NewValue THEN 0 ELSE 1 END, Result = CASE WHEN OldValue = NewValue THEN 'PASS' ELSE 'FAIL' END WHERE CheckName LIKE 'Total %';

/* ---------- RESULT 1: summary ---------- */
SELECT Seq, CheckName, OldValue, NewValue, Differences, Result FROM #r ORDER BY Seq;
SELECT CASE WHEN EXISTS (SELECT 1 FROM #r WHERE Result = 'FAIL') THEN 'DIFFERENCES FOUND - see the lines above and the lists below' ELSE 'ALL MOVEMENTS MATCH' END AS Overall,
       (SELECT COUNT(*) FROM #r WHERE Result = 'PASS') AS Passed, (SELECT COUNT(*) FROM #r WHERE Result = 'FAIL') AS Failed;

/* ---------- RESULT 2: differing fiscal year x account lines (empty = good) ---------- */
SELECT TOP 100 COALESCE(o.YearName, n.YearName) AS FiscalYear, COALESCE(o.Acc, n.Acc) AS AccountID,
       o.Dr AS OldDebit, n.Dr AS NewDebit, o.Cr AS OldCredit, n.Cr AS NewCredit
FROM #oy o FULL JOIN #ny n ON n.YearName = o.YearName AND n.Acc = o.Acc
WHERE o.Acc IS NULL OR n.Acc IS NULL OR o.Dr <> n.Dr OR o.Cr <> n.Cr
ORDER BY 1, 2;

/* ---------- RESULT 3: differing vouchers (empty = good) ---------- */
SELECT TOP 100 COALESCE(o.Vid, n.Vid) AS VoucherId, o.Lines AS OldLines, n.Lines AS NewLines, o.Dr AS OldDebit, n.Dr AS NewDebit, o.Cr AS OldCredit, n.Cr AS NewCredit
FROM #ov o FULL JOIN #nv n ON n.Vid = o.Vid
WHERE o.Vid IS NULL OR n.Vid IS NULL OR o.Lines <> n.Lines OR o.Dr <> n.Dr OR o.Cr <> n.Cr
ORDER BY 1;

/* ---------- RESULT 4: entered in KSVJClone after the copy (information) ---------- */
SELECT TOP 100 n.Id AS AccountTransactionId, n.Vid AS VoucherId, n.Acc AS AccountID, n.Dt AS TransactionDate, n.Dr AS Debit, n.Cr AS Credit
FROM #n n WHERE NOT EXISTS (SELECT 1 FROM #o o WHERE o.Id = n.Id) ORDER BY n.Id;
GO
