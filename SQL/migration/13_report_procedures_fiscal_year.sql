USE [KSVJClone];
GO
/* ==========================================================================
   STEP 13 - ledger and trial balance procedures that understand the opening balance of EACH fiscal year
   Run AFTER the migration (steps 01 to 12).

   The opening balances of KSVJ are kept per fiscal year (FiscalYearOB.FiscalYearId: one row per account and year).
   AccountLedger and Account_TrailBalance_Detail_Temp_Insert (which also feeds the financial statements) read FiscalYearOB
   without a fiscal year and add every earlier transaction, so with several years of opening balances they showed
   one opening row PER YEAR (6 for each account) and the balances were wrong, e.g. cash in hand (General Fund) at
   31-10-2026: ledger 287,065 instead of 32,234.

   AccountLedger
     - uses the opening balance of the fiscal year that holds the report start date (or @ActiveFiscalYearID)
     - plus only the transactions of that fiscal year before the start date
   Account_TrailBalance_Detail_Temp_Insert
     - same rule for the opening balance (the fixed date 2025-07-01 test is gone)
     - closing balance is worked out from the sign of (opening + movement), so it also works for accounts starting with 6
       (before, accounts whose number starts with 6, 7, 8 or 9 got no closing balance)
     - group totals use the new id lengths (10, 7, 4, 2, 1, the original lengths - the ids are copied as they are)

   The old text of each procedure is saved first in dbo.Migration_ProcBackup (name "... before step 13").
   Tested on a copy of the migrated database: ledgers of 7 account / year combinations and the trial balance of 5 fiscal
   years agree to the paisa with opening balance + movement taken straight from the tables.
   ========================================================================== */
SET NOCOUNT ON;

IF OBJECT_ID('dbo.Account_IdMap') IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.Account_IdMap)
BEGIN RAISERROR('Account_IdMap is empty: run the migration first.', 16, 1); RETURN; END

IF OBJECT_ID('dbo.Migration_ProcBackup') IS NULL
    CREATE TABLE dbo.Migration_ProcBackup
    (
        BackupId   int IDENTITY(1,1) PRIMARY KEY,
        ProcName   sysname       NOT NULL,
        BackedUpOn datetime      NOT NULL DEFAULT (GETDATE()),
        Definition nvarchar(max) NOT NULL
    );

INSERT INTO dbo.Migration_ProcBackup (ProcName, Definition)
SELECT 'AccountLedger before step 13', OBJECT_DEFINITION(OBJECT_ID('dbo.AccountLedger'))
WHERE OBJECT_ID('dbo.AccountLedger') IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.Migration_ProcBackup WHERE ProcName = 'AccountLedger before step 13')
  AND OBJECT_DEFINITION(OBJECT_ID('dbo.AccountLedger')) NOT LIKE '%@FYId%';

INSERT INTO dbo.Migration_ProcBackup (ProcName, Definition)
SELECT 'Account_TrailBalance_Detail_Temp_Insert before step 13', OBJECT_DEFINITION(OBJECT_ID('dbo.Account_TrailBalance_Detail_Temp_Insert'))
WHERE OBJECT_ID('dbo.Account_TrailBalance_Detail_Temp_Insert') IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.Migration_ProcBackup WHERE ProcName = 'Account_TrailBalance_Detail_Temp_Insert before step 13')
  AND OBJECT_DEFINITION(OBJECT_ID('dbo.Account_TrailBalance_Detail_Temp_Insert')) NOT LIKE '%@FYId%';
GO
ALTER PROCEDURE [dbo].[AccountLedger]
(
    @AccountIDNew       VARCHAR(100)  = NULL,
    @ChequeNo           VARCHAR(100)  = NULL,
    @DateFrom           DATETIME      = NULL,
    @DateTo             DATETIME      = NULL,
    @CompanyId          VARCHAR(50)   = NULL,
    @CountryId          VARCHAR(50)   = NULL,
    @CurrencyCode       VARCHAR(100)  = NULL,
    @SessionID          VARCHAR(100)  = NULL,
    @VoucherType        VARCHAR(100)  = NULL,
    @ActiveFiscalYearID VARCHAR(100)  = NULL,
    @BrokerId           VARCHAR(100)  = NULL,
    @HoldPayment        VARCHAR(100)  = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
 
    /*------------------------------------------------------------------
      1. Default & normalise date range
         FIX: normalise to exact datetime boundaries once here so that
         no CONVERT(DATE, column) is ever needed in WHERE clauses,
         keeping every filter sargable.
    ------------------------------------------------------------------*/
    IF @DateFrom IS NULL SET @DateFrom = '2000-01-01';
    IF @DateTo   IS NULL SET @DateTo   = CONVERT(VARCHAR, GETDATE(), 23);  -- today as date string
 
    -- Normalise to day boundaries (same intent as original string concat)
    SET @DateFrom = CAST(CAST(@DateFrom AS DATE) AS DATETIME);              -- 00:00:00.000
    SET @DateTo   = DATEADD(MILLISECOND, -3,
                        DATEADD(DAY, 1,
                            CAST(CAST(@DateTo AS DATE) AS DATETIME)));      -- 23:59:59.997
 
    /*------------------------------------------------------------------
      2. Session-scoped temp table (replaces @MyTable2 table variable).
         Table variable has no statistics and causes poor cardinality
         estimates when the row count is large; a #temp table gets stats
         and can be indexed.
         Schema is identical to original @MyTable2.
    ------------------------------------------------------------------*/
    IF OBJECT_ID('tempdb..#Ledger') IS NOT NULL DROP TABLE #Ledger;
 
    CREATE TABLE #Ledger
        (
            RowID            INT            IDENTITY(1,1),
            AccountIdNew     VARCHAR(50),        -- was VARCHAR(14); AccountID can vary
            AccountTitle     VARCHAR(2000),
            BrokerName       VARCHAR(500),       -- was VARCHAR(100); SupplierName may be longer
            TransactionDate  DATETIME,
            VoucherDate      DATETIME,
            Narration        VARCHAR(4000),
            Debit            DECIMAL(18,4),
            Credit           DECIMAL(18,4),
            ChequeNumber     NVARCHAR(4000),
            MasterAccount    NVARCHAR(4000),
            VoucherIDNType   VARCHAR(200),       -- was VARCHAR(100); TransTag+'-'+VoucherId can exceed 100
            VoucherID        VARCHAR(100),
            VoucherNature    VARCHAR(500),       -- was VARCHAR(100); VoucherNature text can be long
            NatureOfPayment  VARCHAR(200),       -- was VARCHAR(100)
            IsAdvancePayment VARCHAR(200),       -- was VARCHAR(100)
            GIRNumber        VARCHAR(MAX),       -- was VARCHAR(100); STRING_AGG of InventoryIds is unbounded
            PONumber         VARCHAR(MAX),       -- was VARCHAR(100); STRING_AGG of PONos is unbounded
            InvoiceId        VARCHAR(200),       -- was VARCHAR(100); COALESCE of two ID columns
            VoucherType      VARCHAR(200),       -- was VARCHAR(100); TransTag source may exceed 100
            VoucherIDForOrder VARCHAR(200),      -- was VARCHAR(100); AccountTransactionId
            VoucherDetailID  VARCHAR(200),       -- was VARCHAR(100); VoucherDetailId
            TransTag         VARCHAR(1000),
            CurrencyCode     VARCHAR(100),
            HoldPayments     VARCHAR(100),
            ContraAccountId  VARCHAR(2000),      -- was VARCHAR(100); stores AccountTitle from Account_Master1
            AdvanceID        VARCHAR(200),       -- was VARCHAR(100)
            DebitNoteID      VARCHAR(100),
            CreditNoteID     VARCHAR(100),
            NarrationRDLC    VARCHAR(4000),
            CONSTRAINT PK_Ledger PRIMARY KEY CLUSTERED (RowID)
        );
 
    /*------------------------------------------------------------------
      3. Pre-aggregate PO numbers and GR numbers once.
         Same CTEs as original ? extracted here so they run once and
         feed both the temp-table insert below without re-execution.
    ------------------------------------------------------------------*/
    IF OBJECT_ID('tempdb..#POAgg') IS NOT NULL DROP TABLE #POAgg;
    IF OBJECT_ID('tempdb..#GRAgg') IS NOT NULL DROP TABLE #GRAgg;
 
    SELECT VoucherID,
           STRING_AGG(PONo, ', ') AS PONo
    INTO   #POAgg
    FROM (
        SELECT DISTINCT VoucherID, PONo
        FROM   Account_Transaction
        WHERE  ISNULL(PONo, 0) > 0
    ) x
    GROUP BY VoucherID;
 
    SELECT VoucherID,
           STRING_AGG(InventoryId, ', ') AS InventoryId
    INTO   #GRAgg
    FROM (
        SELECT DISTINCT VoucherID, InventoryId
        FROM   Account_Transaction
        WHERE  ISNULL(InventoryId, 0) > 0
    ) x
    GROUP BY VoucherID;
 
    /*------------------------------------------------------------------
      4. Opening Balance row
         FIX: correlated EXISTS replaced with a pre-date CTE join so
         Account_VoucherEMaster is scanned once; date comparison is on
         the raw column value (sargable).
    ------------------------------------------------------------------*/
    -- Opening balances are per fiscal year (FiscalYearOB.FiscalYearId): use the fiscal year that holds @DateFrom and only the
    -- transactions of that year before @DateFrom (not every earlier year, not every year's opening balance).
    DECLARE @FYId int, @FYFrom datetime;
    SET @FYId = CASE WHEN LTRIM(RTRIM(ISNULL(@ActiveFiscalYearID, ''))) NOT LIKE '%[^0-9]%' AND LTRIM(RTRIM(ISNULL(@ActiveFiscalYearID, ''))) <> '' THEN CONVERT(int, LTRIM(RTRIM(@ActiveFiscalYearID))) END;
    IF NOT EXISTS (SELECT 1 FROM FiscalYear f WHERE f.FiscalYearId = @FYId AND f.CompanyID = @CompanyId) SET @FYId = NULL;
    IF @FYId IS NULL
        SELECT TOP 1 @FYId = f.FiscalYearId FROM FiscalYear f
        WHERE f.CompanyID = @CompanyId AND @DateFrom >= f.StartDate AND @DateFrom < DATEADD(DAY, 1, f.EndDate)
        ORDER BY f.StartDate DESC;
    SELECT @FYFrom = StartDate FROM FiscalYear WHERE FiscalYearId = @FYId AND CompanyID = @CompanyId;

    ;WITH PreDateVouchers AS
    (
        SELECT VoucherId
        FROM   Account_VoucherEMaster
        WHERE  COALESCE(ChequeDate, VoucherDate) < @DateFrom   -- sargable
          AND (@FYFrom IS NULL OR COALESCE(ChequeDate, VoucherDate) >= @FYFrom)
    )
    INSERT INTO #Ledger
    (
        TransactionDate, VoucherDate, VoucherType, VoucherIDNType,
        VoucherID, VoucherNature, NatureOfPayment, IsAdvancePayment,
        GIRNumber, PONumber, InvoiceId, VoucherIDForOrder, VoucherDetailID,
        AccountTitle, ChequeNumber, AccountIdNew, Narration,
        Debit, Credit,
        BrokerName, HoldPayments, ContraAccountId,
        AdvanceID, DebitNoteID, CreditNoteID, NarrationRDLC
    )
    SELECT
        TransactionDate  = DATEADD(DAY, -1, @DateFrom),
        VoucherDate      = @DateFrom,
        VoucherType      = 'OB',
        VoucherIDNType   = '',
        VoucherID        = '',
        VoucherNature    = '',
        NatureOfPayment  = '',
        IsAdvancePayment = '',
        GIRNumber        = '',
        PONumber         = '',
        InvoiceId        = '',
        VoucherIDForOrder= '',
        VoucherDetailID  = '',
        am.AccountTitle,
        ChequeNumber     = '',
        AccountIDNew     = am.AccountID,
        Narration        = 'Opening Balance',
        Debit            = ISNULL(SUM(a.Debit),  0) + ISNULL(fy.Debit,  0),
        Credit           = ISNULL(SUM(a.Credit), 0) + ISNULL(fy.Credit, 0),
        BrokerName       = '',
        HoldPayments     = '',
        ContraAccountId  = '',
        AdvanceID        = '',
        DebitNoteID      = '0',
        CreditNoteID     = '0',
        NarrationRDLC    = ''
    FROM Account_Master1 am
    LEFT JOIN Account_Transaction a
           ON  am.AccountID    = a.AccountIDNew
           AND a.CompanyId     = @CompanyId
           AND a.VoucherID    IN (SELECT VoucherId FROM PreDateVouchers)  -- CTE, not correlated
    LEFT JOIN FiscalYearOB fy
           ON  fy.AccountID    = am.AccountID
           AND fy.FiscalYearId = @FYId
           AND fy.CompanyID    = am.CompanyID
    WHERE  am.AccountID = @AccountIDNew
    GROUP BY
        am.AccountID,
        am.AccountTitle,
        fy.Debit,
        fy.Credit;
 
    /*------------------------------------------------------------------
      5. Transaction rows for the requested date range
         FIX: date filter on raw COALESCE column vs pre-normalised
         params ? sargable, no CONVERT(DATE, ...) on the column.
         All original joins, filters, and columns preserved exactly.
    ------------------------------------------------------------------*/
    INSERT INTO #Ledger
    (
        TransactionDate, VoucherDate, VoucherType, VoucherIDNType,
        VoucherID, VoucherNature, NatureOfPayment, IsAdvancePayment,
        GIRNumber, PONumber, InvoiceId, VoucherIDForOrder, VoucherDetailID,
        AccountTitle, ChequeNumber, AccountIdNew, Narration,
        Debit, Credit,
        BrokerName, HoldPayments, ContraAccountId,
        AdvanceID, DebitNoteID, CreditNoteID, NarrationRDLC
    )
    SELECT
        TransactionDate  = f.VoucherDate,
        VoucherDate      = COALESCE(f.ChequeDate, f.VoucherDate),
        VoucherType      = t.TransTag,
        VoucherIDNType   = ISNULL(t.TransTag, '') + '-' + CONVERT(VARCHAR(100), t.VoucherId),
        VoucherID        = CONVERT(VARCHAR(100), t.VoucherId),
        VoucherNature    = g.VoucherNature,
        NatureOfPayment  = f.NatureOfPayment,
        IsAdvancePayment = f.IsAdvancePayment,
        GIRNumber        = gr.InventoryId,
        PONumber         = po.PONo,
        InvoiceId        = COALESCE(CONVERT(VARCHAR(100), t.InvoiceId),
                                    CONVERT(VARCHAR(100), t.SaleInvoiceID)),
        VoucherIDForOrder= t.AccountTransactionId,
        VoucherDetailID  = t.VoucherDetailId,
        AccountTitle     = a.AccountTitle,
        ChequeNumber     = ISNULL(t.ChequeNo, t.InvoiceNo),
        AccountIDNew     = t.AccountIDNew,
        Narration        = t.Narration,
        Debit            = t.Debit,
        Credit           = t.Credit,
        BrokerName       = d.SupplierName,
        HoldPayments     = CASE WHEN t.HoldPayment = '1' THEN 'Marked Hold' ELSE '' END,
        ContraAccountId  = ISNULL(e.AccountTitle, ''),
        AdvanceID        = t.AdvanceID,
        DebitNoteID      = ISNULL(f.DebitNoteId,  0),
        CreditNoteID     = ISNULL(f.CreditNoteId, 0),
        NarrationRDLC    = ''
    FROM Account_Transaction t
    INNER JOIN Account_Master1 a
           ON  t.AccountIDNew  = a.AccountId
           AND t.CompanyID     = a.CompanyId
    LEFT  JOIN Account_VoucherEMaster f
           ON  f.CompanyId     = t.CompanyId
           AND f.VoucherId     = t.VoucherId
    LEFT  JOIN Suppliers d
           ON  d.SupplierID    = t.BrokerID
    LEFT  JOIN Account_Master1 e
           ON  t.ContraAccountId = e.AccountId
           AND t.CompanyID       = e.CompanyId
    LEFT  JOIN Account_VoucherENature g
           ON  g.VoucherNatureId = f.NatureOfPayment
    LEFT  JOIN #POAgg po
           ON  po.VoucherID    = t.VoucherId
    LEFT  JOIN #GRAgg gr
           ON  gr.VoucherID    = t.VoucherId
    WHERE  t.AccountIDNew  = @AccountIDNew
      AND  t.CompanyId     = @CompanyId
      AND  COALESCE(f.ChequeDate, f.VoucherDate) >= @DateFrom   -- sargable
      AND  COALESCE(f.ChequeDate, f.VoucherDate) <= @DateTo     -- sargable
      AND  (t.BrokerID     = @BrokerId     OR @BrokerId     IS NULL OR @BrokerId     IN ('', '0'))
      AND  (t.HoldPayment  = @HoldPayment  OR @HoldPayment  IS NULL OR @HoldPayment  IN ('', '0'))
    ORDER BY
        COALESCE(f.ChequeDate, f.VoucherDate),
        t.VoucherId,
        t.AccountTransactionId;
 
    /*------------------------------------------------------------------
      6. Running total + final result set
         FIX: correlated subquery (re-runs per row) replaced with a
         window function SUM OVER ? O(n) instead of O(n?).
         All original output columns, Narration bold logic,
         RunningBalanceType CASE, and ORDER BY preserved exactly.
    ------------------------------------------------------------------*/
    ;WITH RunningCTE AS
    (
        SELECT
            RowID,
            SUM(ISNULL(Debit - Credit, 0)) OVER (
                ORDER BY     RowID
                ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW
            ) AS RunningTotal
        FROM #Ledger
    )
    SELECT
        a.RowID,
        a.VoucherType,
        a.AccountIdNew,
        a.AccountTitle,
        a.TransactionDate,
        a.VoucherDate,
        Narration        = CASE
                               WHEN a.Narration = 'Opening Balance'
                               THEN '<b>' + a.Narration + '</b>'
                               ELSE a.Narration
                           END,
        NarrationRDLC    = a.NarrationRDLC,
        a.Debit,
        a.Credit,
        a.ChequeNumber,
        a.VoucherIDNType,
        a.VoucherID,
        a.VoucherNature,
        a.NatureOfPayment,
        a.IsAdvancePayment,
        a.GIRNumber,
        a.PONumber,
        InvoiceID        = ISNULL(a.InvoiceId, 0),
        a.VoucherIDForOrder,
        a.VoucherDetailID,
        a.BrokerName,
        a.HoldPayments,
        a.ContraAccountId,
        AdvanceID        = ISNULL(a.AdvanceID, 0),
        a.DebitNoteID,
        a.CreditNoteID,
        RunningBalanceType =
            CASE
                WHEN (a.AccountIdNew LIKE '1%'
                   OR a.AccountIdNew LIKE '2%'
                   OR a.AccountIdNew LIKE '4%'
                   OR a.AccountIdNew LIKE '5%')
                 AND r.RunningTotal <  0 THEN 'Cr'
                WHEN (a.AccountIdNew LIKE '1%'
                   OR a.AccountIdNew LIKE '2%'
                   OR a.AccountIdNew LIKE '4%'
                   OR a.AccountIdNew LIKE '5%')
                 AND r.RunningTotal >= 0 THEN 'Dr'
            END,
        RunningBalance   = ABS(r.RunningTotal)
    FROM  #Ledger a
    INNER JOIN RunningCTE r ON a.RowID = r.RowID
    WHERE a.RowID > 0
    ORDER BY
        a.VoucherDate,
        a.VoucherID,
        a.VoucherIDForOrder;
 
    /*------------------------------------------------------------------
      7. Cleanup
    ------------------------------------------------------------------*/
    DROP TABLE IF EXISTS #Ledger;
    DROP TABLE IF EXISTS #POAgg;
    DROP TABLE IF EXISTS #GRAgg;
 
END
GO

ALTER PROCEDURE [dbo].[Account_TrailBalance_Detail_Temp_Insert] 
( @CompanyID		Varchar(100)=NULL
,@AccountId		varchar(100)=null
,@DateFrom		datetime 	=NULL 
,@DateTo		datetime 	=NULL)

As

--set @DateFrom = @DateFrom + '00:00'
--set @DateTo = @DateTo + '23:59:59'
	SET @DateFrom = DATEADD(DAY, 0, CONVERT(DATETIME, @DateFrom))
	SET @DateTo   = DATEADD(SECOND, -1, DATEADD(DAY, 1, CONVERT(DATETIME, @DateTo)))

Begin

-- Opening balances are per fiscal year: use the fiscal year that holds @DateFrom (FiscalYearOB.FiscalYearId)
DECLARE @FYId int, @FYFrom datetime;
SELECT TOP 1 @FYId = f.FiscalYearId, @FYFrom = f.StartDate FROM FiscalYear f
WHERE f.CompanyID = @CompanyID AND @DateFrom >= f.StartDate AND @DateFrom < DATEADD(DAY, 1, f.EndDate) ORDER BY f.StartDate DESC;

Truncate Table Account_TrailBalance_Detail_Temp


if @AccountID<>'0' Set @AccountID=@AccountID+'%'
Update b set b.TransactionDate=a.VoucherDate, b.ChequeDate=a.ChequeDate 
from Account_VoucherEMaster a
Join Account_transaction b on a.VoucherId=b.VoucherId 
Where a.VoucherType in ('PV')
and (b.TransactionDate<>a.VoucherDate or b.ChequeDate<>a.ChequeDate) 

-- Check if the index on Account_transaction exists
IF NOT EXISTS (SELECT 1 
               FROM sys.indexes 
               WHERE name = 'idx_Account_Transaction_AccountIDNew_CompanyID' 
               AND object_id = OBJECT_ID('Account_transaction'))
BEGIN
    CREATE INDEX idx_Account_Transaction_AccountIDNew_CompanyID 
    ON Account_transaction (AccountIDNew, CompanyID);
END

-- Check if the index on FiscalYearOB exists
IF NOT EXISTS (SELECT 1 
               FROM sys.indexes 
               WHERE name = 'idx_FiscalYearOB_AccountID' 
               AND object_id = OBJECT_ID('FiscalYearOB'))
BEGIN
    CREATE INDEX idx_FiscalYearOB_AccountID 
    ON FiscalYearOB (AccountID);
END

-- Check if the index on Account_Master1 exists
IF NOT EXISTS (SELECT 1 
               FROM sys.indexes 
               WHERE name = 'idx_Account_Master1_CompanyID_AccountID' 
               AND object_id = OBJECT_ID('Account_Master1'))
BEGIN
    CREATE INDEX idx_Account_Master1_CompanyID_AccountID 
    ON Account_Master1 (CompanyID, AccountID);
END;

-- Using CTEs to simplify and optimize the query
WITH AccountTitles AS (
    SELECT 
        AccountID,
        CompanyID,
        AccountTitle=UPPER(AccountTitle),
        IsHeadAccount,
        IsChildOf
    FROM Account_Master1 a
	where a.IsHeadAccount='N'
),
FiscalYearOpeningBalances AS (
    SELECT
    COALESCE(fy.AccountID, tx.AccountIDNew) AS AccountID,
    ISNULL(fy.Debit,0) AS fyDebit,
    ISNULL(fy.Credit,0) AS fyCredit,
    ISNULL(tx.Debit,0) as txDebit,
    ISNULL(tx.Credit,0) as txCredit,
    Case When CONVERT(NUMERIC(18,2),
        ABS(ISNULL(fy.Debit,0) + ISNULL(tx.Debit,0))
    )-CONVERT(NUMERIC(18,2),
        ABS(ISNULL(fy.Credit,0) + ISNULL(tx.Credit,0))) >0 
    Then 
      ABS(ISNULL(fy.Debit,0) + ISNULL(tx.Debit,0))-CONVERT(NUMERIC(18,2),
        ABS(ISNULL(fy.Credit,0) + ISNULL(tx.Credit,0)))
     Else 0 End AS Debit,
   
    Case When CONVERT(NUMERIC(18,2),
        ABS(ISNULL(fy.Credit,0) + ISNULL(tx.Credit,0))
    -CONVERT(NUMERIC(18,2),
        ABS(ISNULL(fy.Debit,0) + ISNULL(tx.Debit,0))
    )) > 0 then 
    CONVERT(NUMERIC(18,2),
        ABS(ISNULL(fy.Credit,0) + ISNULL(tx.Credit,0))
    -CONVERT(NUMERIC(18,2),
        ABS(ISNULL(fy.Debit,0) + ISNULL(tx.Debit,0))
    ))
    Else 0 END
    AS Credit
FROM (SELECT * FROM FiscalYearOB WHERE CompanyID = @CompanyID AND FiscalYearId = @FYId) fy
FULL OUTER JOIN
(
    SELECT
        AccountIDNew,
        SUM(ISNULL(Debit,0))  AS Debit,
        SUM(ISNULL(Credit,0)) AS Credit
    FROM Account_transaction
    WHERE 
        COALESCE(ChequeDate, TransactionDate) < @DateFrom
        AND (@FYFrom IS NULL OR COALESCE(ChequeDate, TransactionDate) >= @FYFrom)
        AND CompanyID = @CompanyID
    GROUP BY AccountIDNew
) tx
ON tx.AccountIDNew = fy.AccountID
--where fy.AccountID IN ('21010010050117','21010010050122','21010010050113')
),

OpeningBalances AS (
    SELECT 
        a.CompanyID,
        a.AccountIDNew,
         
        --Convert(numeric(18,2), SUM(Isnull(a.Debit,0))) AS DebitSum,
        --Convert(numeric(18,2), SUM(Isnull(a.Credit,0))) AS CreditSum
        CASE WHEN (a.AccountIDNew LIKE '1%' 
          OR a.AccountIDNew LIKE '5%') 
        THEN CONVERT(NUMERIC(18,2),
             ABS(SUM(ISNULL(a.Debit,0)) - SUM(ISNULL(a.Credit,0))))
        ELSE 0 
    END AS DebitSum,

    CASE 
        WHEN (a.AccountIDNew LIKE '2%' 
          OR a.AccountIDNew LIKE '3%' 
          OR a.AccountIDNew LIKE '4%') AND fyob.Debit=0  
        THEN CONVERT(NUMERIC(18,2),
             ABS(SUM(ISNULL(a.Credit,0)) - SUM(ISNULL(a.Debit,0))))
        
        ELSE 0 
    END AS CreditSum
    FROM Account_transaction a 
	join Account_Master1 b on a.AccountIDNew=b.AccountID
    Left Join FiscalYearOpeningBalances fyob on a.AccountIDNew=fyob.AccountID 
--    WHERE  CONVERT(DATE, COALESCE(a.ChequeDate, a.TransactionDate))  < @DateFrom
    WHERE 
--	CONVERT(DATE, COALESCE(a.ChequeDate, a.TransactionDate))  >= '2024-06-30' AND  
--	CONVERT(DATE, COALESCE(a.ChequeDate, a.TransactionDate))  < @DateFrom 
	COALESCE(a.ChequeDate, a.TransactionDate)  < @DateFrom 
    GROUP BY a.CompanyID, a.AccountIDNew,fyob.Debit
),

--CombinedOpeningBalances AS (
--    SELECT
--        COALESCE(ob.CompanyID, @CompanyID) AS CompanyID,
--        COALESCE(ob.AccountIDNew, fy.AccountIDNew) AS AccountIDNew,
--        ISNULL(ob.Debit,0)  + ISNULL(fy.Debit,0)  AS Debit,
--        ISNULL(ob.Credit,0) + ISNULL(fy.Credit,0) AS Credit
--    FROM OpeningBalances ob
--    FULL OUTER JOIN FiscalYearOpeningBalances fy
--        ON ob.AccountIDNew = fy.AccountID
--),
CurrentBalances AS (
    SELECT 
        a.CompanyID,
        a.AccountIDNew,
        Convert(numeric(18,2), SUM(Isnull(a.Debit,0))) AS DebitSum,
        Convert(numeric(18,2), SUM(Isnull(a.Credit,0))) AS CreditSum
    FROM Account_transaction a 
	join Account_Master1 b on a.AccountIDNew=b.AccountID
--    WHERE CONVERT(DATE, COALESCE(a.ChequeDate, a.TransactionDate)) BETWEEN @DateFrom AND @DateTo
    WHERE 
    --COALESCE(a.ChequeDate, a.TransactionDate) >= @DateFrom
    --AND COALESCE(a.ChequeDate, a.TransactionDate) < DATEADD(DAY, 1, @DateTo)
	COALESCE(a.ChequeDate, a.TransactionDate) BETWEEN @DateFrom AND @DateTo
	----COALESCE(a.ChequeDate, a.TransactionDate) >= @DateFrom
	----AND COALESCE(a.ChequeDate, a.TransactionDate) < DATEADD(DAY, 1, @DateTo)
	------CONVERT(DATE, a.TransactionDate) BETWEEN @DateFrom AND @DateTo
    GROUP BY a.CompanyID, a.AccountIDNew
),
AccountTransactionsSum AS (
    SELECT 
        b.CompanyID,
        b.AccountID,
		Convert(numeric(18,2), SUM(CASE WHEN CONVERT(DATE, COALESCE(a.ChequeDate, a.TransactionDate)) < @DateTo THEN a.Credit - a.Debit ELSE 0 END)) AS TotalBeforeDateTo 
	FROM Account_Master1 b
    LEFT JOIN Account_transaction a 
	ON a.AccountIDNew = b.AccountID AND a.CompanyID = b.CompanyID
	WHERE b.IsHeadAccount = 'N'
	AND COALESCE(a.ChequeDate, a.TransactionDate) BETWEEN @DateFrom AND @DateTo
    --AND COALESCE(a.ChequeDate, a.TransactionDate) >= @DateFrom
    --AND COALESCE(a.ChequeDate, a.TransactionDate) < DATEADD(DAY, 1, @DateTo)

--WHERE b.IsHeadAccount = 'N'
--	  AND COALESCE(a.ChequeDate, a.TransactionDate) BETWEEN @DateFrom AND @DateTo
--	  --AND COALESCE(a.ChequeDate, a.TransactionDate) >= @DateFrom
--	  --AND COALESCE(a.ChequeDate, a.TransactionDate) < DATEADD(DAY, 1, @DateTo) 
    GROUP BY b.CompanyID, b.AccountID
)

INSERT INTO Account_TrailBalance_Detail_Temp
(
    CompanyID, IsHeadAccount, MainAccount, IsChildOf, 
    IsChildOfName, AccountID, AccountTitle, OpeningDebit, 
    OpeningCredit, CurrentDebit, CurrentCredit, ClosingDebit, ClosingCredit
)
SELECT 
    b.CompanyID,
    b.IsHeadAccount,
    (SELECT AccountTitle=UPPER(bb.AccountTitle) FROM AccountTitles bb WHERE bb.AccountID = LEFT(b.AccountID, 1) AND bb.CompanyID = b.CompanyID AND bb.IsChildOf IS NULL) AS MainAccount,
    b.IsChildOf,
    (SELECT ISNULL(UPPER(z.AccountTitle), '') FROM AccountTitles z WHERE z.CompanyID = b.CompanyID AND z.IsHeadAccount = 'Y' AND z.AccountID = b.IsChildOf) AS IsChildOfName,
    b.AccountID,
    AccountTitle=UPPER(b.AccountTitle),
    --Convert(Numeric(18,2),(ISNULL(oa.DebitSum, 0) + ISNULL(fyob.Debit, 0))) AS OpeningDebit,
    --Convert(Numeric(18,2),(ISNULL(oa.CreditSum, 0) + ISNULL(fyob.Credit, 0))) AS OpeningCredit,
    Convert(Numeric(18,2),(ISNULL(fyob.Debit, 0))) AS OpeningDebit,
    Convert(Numeric(18,2),(ISNULL(fyob.Credit, 0))) AS OpeningCredit,
    Convert(Numeric(18,2),(ISNULL(ca.DebitSum, 0))) AS CurrentDebit,
    Convert(Numeric(18,2),(ISNULL(ca.CreditSum, 0))) AS CurrentCredit,
    CASE WHEN (Convert(Numeric(18,2), ISNULL(fyob.Debit, 0)) + Convert(Numeric(18,2), ISNULL(ca.DebitSum, 0))) - (Convert(Numeric(18,2), ISNULL(fyob.Credit, 0)) + Convert(Numeric(18,2), ISNULL(ca.CreditSum, 0))) > 0 THEN (Convert(Numeric(18,2), ISNULL(fyob.Debit, 0)) + Convert(Numeric(18,2), ISNULL(ca.DebitSum, 0))) - (Convert(Numeric(18,2), ISNULL(fyob.Credit, 0)) + Convert(Numeric(18,2), ISNULL(ca.CreditSum, 0))) ELSE 0 END AS ClosingDebit,
    CASE WHEN (Convert(Numeric(18,2), ISNULL(fyob.Debit, 0)) + Convert(Numeric(18,2), ISNULL(ca.DebitSum, 0))) - (Convert(Numeric(18,2), ISNULL(fyob.Credit, 0)) + Convert(Numeric(18,2), ISNULL(ca.CreditSum, 0))) < 0 THEN -((Convert(Numeric(18,2), ISNULL(fyob.Debit, 0)) + Convert(Numeric(18,2), ISNULL(ca.DebitSum, 0))) - (Convert(Numeric(18,2), ISNULL(fyob.Credit, 0)) + Convert(Numeric(18,2), ISNULL(ca.CreditSum, 0)))) ELSE 0 END AS ClosingCredit
FROM 
    AccountTitles b
    --LEFT JOIN OpeningBalances oa ON oa.CompanyID = b.CompanyID AND oa.AccountIDNew = b.AccountID
    LEFT JOIN CurrentBalances ca ON ca.CompanyID = b.CompanyID AND ca.AccountIDNew = b.AccountID
    LEFT JOIN FiscalYearOpeningBalances fyob ON fyob.AccountID = b.AccountID
    --LEFT JOIN AccountTransactionsSum ats ON ats.CompanyID = b.CompanyID AND ats.AccountID = b.AccountID
WHERE 
    b.CompanyID = @CompanyID 
	AND (b.AccountID like @AccountId or @AccountId is null or @AccountId='0')
    AND b.IsHeadAccount = 'N';




Delete aa from Account_TrailBalance_Detail_Temp aa
Where (OpeningCredit=0 and OpeningDebit=0 and CurrentDebit=0 
and CurrentCredit=0 and ClosingDebit=0 and ClosingCredit=0);

WITH UniqueAccountIDs AS (
    SELECT DISTINCT LEFT(AccountID, 10) AS AccountID
    FROM Account_TrailBalance_Detail_Temp
    WHERE (OpeningCredit <> 0 OR OpeningDebit <> 0 OR CurrentDebit <> 0 
           OR CurrentCredit <> 0 OR ClosingDebit <> 0 OR ClosingCredit <> 0)
), FilteredAccounts AS (
    SELECT DISTINCT 
        aa.AccountID,
        aa.AccountTitle,
        aa.IsHeadAccount
    FROM Account_Master1 aa
    WHERE aa.IsHeadAccount = 'Y'
      AND (
          aa.AccountID IN (SELECT LEFT(AccountID, 10) FROM UniqueAccountIDs)
          OR aa.AccountID IN (SELECT LEFT(AccountID, 7) FROM UniqueAccountIDs)
          OR aa.AccountID IN (SELECT LEFT(AccountID, 4) FROM UniqueAccountIDs)
          OR aa.AccountID IN (SELECT LEFT(AccountID, 2) FROM UniqueAccountIDs)
          OR aa.AccountID IN (SELECT LEFT(AccountID, 1) FROM UniqueAccountIDs)
      )
)

-- Insert the filtered results into Account_TrailBalance_Detail_Temp
INSERT INTO Account_TrailBalance_Detail_Temp (AccountID, AccountTitle, IsHeadAccount)
SELECT AccountID, AccountTitle, IsHeadAccount
FROM FilteredAccounts
ORDER BY AccountID;

--/// Updating Group Account Sum
UPDATE xx 
SET 
    xx.OpeningDebit = ISNULL(x.OpeningDebit, 0),
    xx.OpeningCredit = ISNULL(x.OpeningCredit, 0),
    xx.CurrentDebit = ISNULL(x.CurrentDebit, 0),
    xx.CurrentCredit = ISNULL(x.CurrentCredit, 0),
    xx.ClosingDebit = ISNULL(x.ClosingDebit, 0),
    xx.ClosingCredit = ISNULL(x.ClosingCredit, 0)
FROM
(
    SELECT 
        LTRIM(RTRIM(bb.AccountID)) AS AccountID,  -- Remove leading and trailing spaces from bb.AccountID
        OpeningDebit = SUM(ISNULL(aa.OpeningDebit, 0)),
        OpeningCredit = SUM(ISNULL(aa.OpeningCredit, 0)),  
        CurrentDebit = SUM(ISNULL(aa.CurrentDebit, 0)),
        CurrentCredit = SUM(ISNULL(aa.CurrentCredit, 0)),
        ClosingDebit = SUM(ISNULL(aa.ClosingDebit, 0)),
        ClosingCredit = SUM(ISNULL(aa.ClosingCredit, 0))
    FROM 
        Account_TrailBalance_Detail_Temp aa
    JOIN 
        Account_TrailBalance_Detail_Temp bb 
    ON 
        LTRIM(RTRIM(aa.AccountID)) LIKE LTRIM(RTRIM(bb.AccountID)) + '%'  -- Trim spaces for the LIKE condition
    WHERE 
        aa.IsHeadAccount = 'N' AND 
        bb.IsHeadAccount = 'Y'
    GROUP BY 
        LTRIM(RTRIM(bb.AccountID))  -- Group by the trimmed AccountID
) x
JOIN Account_TrailBalance_Detail_Temp xx 
ON LTRIM(RTRIM(xx.AccountId)) = x.AccountID

SELECT
        aa.IsChildOf,
        aa.AccountID,
        ExpHeadName = ISNULL(CONVERT(VARCHAR(100), aa.Level1), '') + '-' + ISNULL(aa.MainAccount, '') + '-' +
                      ISNULL(CONVERT(VARCHAR(100), aa.IsChildOf), '') + '-' + ISNULL(aa.IsChildOfName, ''),
        AccountTitle=UPPER(aa.AccountTitle),
        aa.IsHeadAccount,
        TotLevel = aa.Level1,
        OpeningDebit=Isnull(aa.OpeningDebit,0),
        OpeningCredit=Isnull(aa.OpeningCredit,0),
        CurrentDebit=Isnull(aa.CurrentDebit,0),
        CurrentCredit=Isnull(aa.CurrentCredit,0),
        ClosingDebit=Isnull(aa.ClosingDebit,0),
        ClosingCredit=Isnull(aa.ClosingCredit,0)
FROM Account_TrailBalance_Detail_Temp aa
Order by AccountID

--Select * from Account_TrailBalance_Detail_Temp Where Accountid like '5401001001' +'%'
--Order by Accountid
End
GO
-- check: both procedures are now fiscal-year aware
SELECT OBJECT_NAME(object_id) AS ProcedureName,
       CASE WHEN definition LIKE '%@FYId%' THEN 'fiscal-year aware' ELSE 'NOT CHANGED' END AS State
FROM sys.sql_modules
WHERE object_id IN (OBJECT_ID('dbo.AccountLedger'), OBJECT_ID('dbo.Account_TrailBalance_Detail_Temp_Insert'));
GO