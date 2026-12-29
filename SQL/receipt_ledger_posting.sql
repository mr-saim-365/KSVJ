/* ==========================================================================
   Receipts (Donation History -> "Save & Lock") hit the ACCOUNT LEDGER, with a member / nature tag
   Run once on the website database (KSVJClone). Safe to run again. BACK UP FIRST.

   Before: "Save & Lock" created the receipt voucher (header + the income line) but left it UNPOSTED (IsPost = 0) and wrote
           nothing to Account_Transaction, so the receipt never appeared in the Accounts Ledger.
   Now   : locking a receipt creates the voucher AND posts it: two ledger lines in Account_Transaction (the ledger reads this table)
             Dr  Received-in account (the Debit Account chosen on the receipt: cash / bank)
             Cr  Income account of the receipt nature (tb_member_support_mst.RAccount)
           and IsPost = 1 - the same shape as the posted receipt vouchers that came from the old system.
           Unlock / Unpost already delete the voucher with its ledger lines (sp_tb_member_fee_unLock), so the ledger follows.
           If the voucher cannot be posted (no income account for the nature, account is a group account, no fiscal year for the date)
           the receipt goes back to unlocked and the reason is shown, instead of staying locked without a ledger entry.

   TAG: every receipt ledger line (and voucher) carries MemberId, MemberShipNo, NatureId, NatureName
        (Account_Transaction.*, Account_VoucherEMaster.MemberId / NatureId). The Accounts Ledger can filter on Member and Nature
        (AccountLedger @MemberId / @NatureId). The old receipt vouchers are tagged by this script as well.

   Needs: the tables / procedures of the member fee receipts (sp_tb_member_monthly_fee_ins / _upd, sp_tb_Member_CreateReceiptVoucher ...).
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---------------------------------------------------------------- 1. tag columns */
IF COL_LENGTH('dbo.Account_Transaction', 'MemberId') IS NULL        ALTER TABLE dbo.Account_Transaction ADD MemberId int NULL;
IF COL_LENGTH('dbo.Account_Transaction', 'MemberShipNo') IS NULL    ALTER TABLE dbo.Account_Transaction ADD MemberShipNo varchar(50) NULL;
IF COL_LENGTH('dbo.Account_Transaction', 'NatureId') IS NULL        ALTER TABLE dbo.Account_Transaction ADD NatureId int NULL;
IF COL_LENGTH('dbo.Account_Transaction', 'NatureName') IS NULL      ALTER TABLE dbo.Account_Transaction ADD NatureName varchar(100) NULL;
IF COL_LENGTH('dbo.Account_VoucherEMaster', 'MemberId') IS NULL     ALTER TABLE dbo.Account_VoucherEMaster ADD MemberId int NULL;
IF COL_LENGTH('dbo.Account_VoucherEMaster', 'NatureId') IS NULL     ALTER TABLE dbo.Account_VoucherEMaster ADD NatureId int NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Transaction_Tag' AND object_id = OBJECT_ID('dbo.Account_Transaction'))
    CREATE INDEX IX_Account_Transaction_Tag ON dbo.Account_Transaction (MemberId, NatureId) INCLUDE (AccountIDNew, TransactionDate, VoucherId);
GO

/* ---------------------------------------------------------------- 2. post one receipt voucher to the ledger */
IF OBJECT_ID('dbo.sp_tb_Member_PostReceiptVoucher', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_tb_Member_PostReceiptVoucher AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_tb_Member_PostReceiptVoucher
(
     @VoucherId  bigint
    ,@CompanyID  varchar(100)
)
AS
BEGIN
    SET NOCOUNT ON;

    -- already posted (ledger lines exist): nothing to do
    IF EXISTS (SELECT 1 FROM dbo.Account_Transaction WHERE VoucherId = @VoucherId AND CONVERT(varchar(20), CompanyId) = @CompanyID)
    BEGIN
        UPDATE dbo.Account_VoucherEMaster SET IsPost = 1 WHERE VoucherId = @VoucherId AND ISNULL(IsPost, 0) <> 1;
        RETURN 0;
    END

    DECLARE @TD datetime, @Recv varchar(50), @Inc varchar(50), @Amt decimal(18,2), @DetailId bigint, @Narr nvarchar(4000),
            @FY int, @ChequeNo varchar(100), @MemberId int, @MemberNo varchar(50), @NatureId int, @NatureName varchar(100), @Cur int, @Cty int;

    SELECT @TD = m.VoucherDate, @Recv = m.AccountIDNew, @FY = m.FiscalYearId, @ChequeNo = m.ChequeNo, @Cur = m.Currencyid, @Cty = m.CountryId
    FROM dbo.Account_VoucherEMaster m
    WHERE m.VoucherId = @VoucherId AND CONVERT(varchar(20), m.CompanyId) = @CompanyID;

    IF @TD IS NULL
    BEGIN
        ;THROW 50020, 'The receipt voucher was not found, so it cannot be posted.', 1;
    END

    SELECT TOP 1 @Inc = d.AccountIDNew, @Amt = CONVERT(decimal(18,2), d.Credit), @DetailId = d.VoucherDetailId, @Narr = d.Narration
    FROM dbo.Account_VoucherEDetail d
    WHERE d.VoucherId = @VoucherId AND d.Credit > 0
    ORDER BY d.VoucherDetailId;

    -- the receipt: who and what (the tag)
    SELECT TOP 1 @MemberId = f.memberID, @MemberNo = mm.MemberShipNo, @NatureId = s.SupportId, @NatureName = s.SupportName
    FROM dbo.tb_member_monthly_fee f
    LEFT JOIN dbo.tb_member_mst mm ON mm.memberId = f.memberID
    LEFT JOIN dbo.tb_member_support_mst s ON s.SupportType = f.TransType AND s.SupportId = f.SupportId
    WHERE f.VoucherID = CONVERT(varchar(30), @VoucherId);

    IF ISNULL(@Recv, '') = ''
    BEGIN
        ;THROW 50021, 'The receipt cannot be posted: the Debit Account (received in) is missing.', 1;
    END

    IF ISNULL(@Inc, '') = '' OR ISNULL(@Amt, 0) <= 0
    BEGIN
        ;THROW 50022, 'The receipt cannot be posted: the receipt nature has no income account (Member Support: RAccount) or the amount is empty.', 1;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.Account_Master1 WHERE CONVERT(varchar(20), CompanyID) = @CompanyID AND AccountID = @Recv AND IsHeadAccount = 'N')
    BEGIN
        ;THROW 50023, 'The receipt cannot be posted: the Debit Account is not a transaction account of the chart of accounts.', 1;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.Account_Master1 WHERE CONVERT(varchar(20), CompanyID) = @CompanyID AND AccountID = @Inc AND IsHeadAccount = 'N')
    BEGIN
        ;THROW 50024, 'The receipt cannot be posted: the income account of the receipt nature is not a transaction account of the chart of accounts.', 1;
    END

    IF @FY IS NULL
        SELECT TOP 1 @FY = f.FiscalYearId FROM dbo.FiscalYear f
        WHERE CONVERT(varchar(20), f.CompanyID) = @CompanyID AND @TD >= f.StartDate AND @TD < DATEADD(DAY, 1, f.EndDate)
        ORDER BY f.StartDate DESC;

    IF @FY IS NULL
    BEGIN
        ;THROW 50025, 'The receipt cannot be posted: no fiscal year covers the receipt date.', 1;
    END

    SET @Cur = ISNULL(@Cur, 1);
    SET @Cty = ISNULL(@Cty, 161);

    -- Cr income account
    INSERT INTO dbo.Account_Transaction
        (CompanyId, VoucherId, VoucherDetailId, TransDate, FiscalYearId, TransTag, AccountID, AccountIDNew, ContraAccountId, TransactionDate,
         Narration, ExchangeRate, CurrencyID, CountryId, Debit, Credit, ChequeNo, PDC, HoldPayment, VendorId, CustomerId, LastUpdateDate,
         MemberId, MemberShipNo, NatureId, NatureName)
    VALUES
        (@CompanyID, @VoucherId, @DetailId, @TD, @FY, 'RV', @Inc, @Inc, @Recv, @TD,
         @Narr, 0, @Cur, @Cty, 0, @Amt, @ChequeNo, 0, 0, 0, 0, GETDATE(),
         @MemberId, @MemberNo, @NatureId, @NatureName);

    -- Dr received-in account (cash / bank)
    INSERT INTO dbo.Account_Transaction
        (CompanyId, VoucherId, VoucherDetailId, TransDate, FiscalYearId, TransTag, AccountID, AccountIDNew, ContraAccountId, TransactionDate,
         Narration, ExchangeRate, CurrencyID, CountryId, Debit, Credit, ChequeNo, PDC, HoldPayment, VendorId, CustomerId, LastUpdateDate,
         MemberId, MemberShipNo, NatureId, NatureName)
    VALUES
        (@CompanyID, @VoucherId, @DetailId, @TD, @FY, 'RV', @Recv, @Recv, @Inc, @TD,
         @Narr, 0, @Cur, @Cty, @Amt, 0, @ChequeNo, 0, 0, 0, 0, GETDATE(),
         @MemberId, @MemberNo, @NatureId, @NatureName);

    UPDATE dbo.Account_VoucherEMaster
    SET IsPost = 1, FiscalYearId = @FY, MemberId = @MemberId, NatureId = @NatureId
    WHERE VoucherId = @VoucherId AND CONVERT(varchar(20), CompanyId) = @CompanyID;

    RETURN 0;
END
GO

/* ---------------------------------------------------------------- 3. create the receipt voucher (now also posted + tagged) */
ALTER PROCEDURE [dbo].[sp_tb_Member_CreateReceiptVoucher]
(
     @MemberID    varchar(100) = NULL
    ,@MemberFeeID varchar(100) = NULL
    ,@CompanyID   varchar(100) = NULL
    ,@VoucherID   varchar(100) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @VoucherType varchar(100) =
        (SELECT TOP (1) SupportType FROM tb_Member_Payment_Acc_Det
         WHERE MemberFeeID = @MemberFeeID);

    -- Nothing staged for this fee, or not a receipt type: do nothing.
    IF @VoucherType IS NULL OR @VoucherType NOT IN ('3','6')
        RETURN 0;

    DECLARE @own bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;

    BEGIN TRY
        IF @own = 1 BEGIN TRAN;

        DECLARE @FY int, @TD datetime, @MemberIdTag int, @NatureIdTag int;

        SELECT TOP (1) @TD = a.TransDate FROM tb_Member_Payment_Acc_Det a WHERE a.MemberFeeID = @MemberFeeID;

        SELECT TOP 1 @FY = f.FiscalYearId FROM dbo.FiscalYear f
        WHERE CONVERT(varchar(20), f.CompanyID) = @CompanyID AND @TD >= f.StartDate AND @TD < DATEADD(DAY, 1, f.EndDate)
        ORDER BY f.StartDate DESC;

        SELECT @MemberIdTag = f.memberID, @NatureIdTag = f.SupportId FROM tb_member_monthly_fee f WHERE f.memberFeeID = @MemberFeeID;

        INSERT INTO Account_VoucherEMaster
            (TransDate, VoucherDate, AccountIDNew, Narration, CompanyID, SessionID, CountryID,
             VoucherType, IsPost, ExchangeRate, Currencyid, PDC, InvoiceNo, CashBank,
             FiscalYearId, MemberId, NatureId, ChequeNo, ChequeDate)
        SELECT TOP (1)
             IsNULL(REPLACE(CONVERT(varchar(100), GETDATE(), 106), ' ', '-'), ''),
             a.TransDate,
             a.ReceivedInAccount,
             a.Narration,
             @CompanyID, '0', '161', 'RV', '0', '0', '1', NULL, '0', 'Cash',
             @FY, @MemberIdTag, @NatureIdTag, f.ChequeNo, f.ChequeDate
        FROM tb_Member_Payment_Acc_Det a
        JOIN tb_member_monthly_fee f ON f.memberFeeID = a.MemberFeeID
        WHERE a.MemberFeeID = @MemberFeeID
          AND (a.MemberID = @MemberID OR @MemberID = '' OR @MemberID = '0' OR @MemberID IS NULL);

        IF @@ROWCOUNT = 0
            THROW 50001, 'Receipt voucher master was not created: no staged payment row found.', 1;

        SET @VoucherID = CAST(SCOPE_IDENTITY() AS varchar(100));

        INSERT INTO Account_VoucherEDetail
            (VoucherId, AccountIDNew, Narration, Debit, Credit, InventoryID,
             CompanyID, CurrencyId, ExchangeRate, PaymentType, PDC, DEL)
        SELECT
             @VoucherID, a.IncomeAccount, a.Narration, '0', a.Credit, '',
             @CompanyID, '1', '0', 'Cash', NULL,
             '0'
        FROM tb_Member_Payment_Acc_Det a
        WHERE a.MemberFeeID = @MemberFeeID
          AND (a.MemberID = @MemberID OR @MemberID = '' OR @MemberID = '0' OR @MemberID IS NULL);

        UPDATE tb_member_monthly_fee
        SET VoucherID = @VoucherID
        WHERE memberFeeID = @MemberFeeID;

        -- post it: the two ledger lines (Dr received-in, Cr income), tagged with the member and the nature
        DECLARE @VoucherBig bigint = CONVERT(bigint, @VoucherID);
        EXEC dbo.sp_tb_Member_PostReceiptVoucher @VoucherId = @VoucherBig, @CompanyID = @CompanyID;

        IF @own = 1 COMMIT TRAN;
        RETURN 0;
    END TRY
    BEGIN CATCH
        IF @own = 1 AND @@TRANCOUNT > 0 ROLLBACK TRAN;
        THROW;   -- the caller unlocks the receipt and shows the reason
    END CATCH
END
GO

/* ---------------------------------------------------------------- 4. save / save & lock: a failed posting un-locks the receipt (patched copy of the procedures) */
ALTER PROCEDURE [dbo].[sp_tb_member_monthly_fee_ins]
(
     @memberFeeID       varchar(500) = NULL
    ,@AccountID         varchar(500) = NULL
    ,@SupportId         varchar(500) = NULL
    ,@TransType         varchar(500) = NULL
    ,@memberID          varchar(500) = NULL
    ,@FeeSlabID         varchar(500) = NULL
    ,@MonthID           varchar(500) = NULL
    ,@TransDate         varchar(500) = NULL
    ,@ChequeDate        varchar(500) = NULL
    ,@ChequeNo          varchar(500) = NULL
    ,@Credit            varchar(500) = NULL
    ,@Debit             varchar(500) = NULL
    ,@Narration         varchar(500) = NULL
    ,@PostDate          varchar(500) = NULL
    ,@VoucherID         varchar(500) = NULL
    ,@PaymentMode       varchar(100) = NULL
    ,@Locked            varchar(100) = NULL
    ,@CompanyId         varchar(100) = NULL
    ,@Name              varchar(200) = NULL
    ,@Country           varchar(200) = NULL
)
AS
BEGIN
    DECLARE @errornumber int, @errormessage varchar(255), @dbaction varchar(255), @rtn int
    SELECT @dbaction = 'insert'

    EXEC @rtn = sp_tb_member_monthly_fee_chk
          @dbaction     = @dbaction
        , @memberFeeID  = @memberFeeID
        , @AccountID    = @AccountID
        , @TransType    = @TransType
        , @memberID     = @memberID
        , @FeeSlabID    = @FeeSlabID
        , @MonthID      = @MonthID
        , @TransDate    = @TransDate
        , @ChequeDate   = @ChequeDate
        , @ChequeNo     = @ChequeNo
        , @Credit       = @Credit
        , @Debit        = @Debit
        , @Narration    = @Narration
        , @PostDate     = @PostDate
        , @VoucherID    = @VoucherID
        , @Name         = @Name
        , @Country      = @Country

    IF @rtn != 0
    BEGIN
        RETURN @rtn
    END

    BEGIN TRAN

    -- FIX: removed the original's unconditional, unscoped
    -- "DELETE FROM tb_Member_Payment_Acc_Det" (no WHERE clause at all) that
    -- ran here on every single insert for every member. A brand-new record
    -- has no MemberFeeID yet, so there's no logical stale detail row for it
    -- to clean up - this statement never made sense in an insert context and
    -- has been removed entirely rather than guessed at.

    INSERT INTO tb_member_monthly_fee
        (AccountID, TransType, SupportId, memberID, FeeSlabID, MonthID, TransDate,
         ChequeDate, ChequeNo, Credit, Debit, Narration, PostDate, VoucherID,
         PaymentMode, Locked, Name, Country)
    VALUES
        (@AccountID, @TransType, @SupportId, @memberID, @FeeSlabID, @MonthID, @TransDate,
         @ChequeDate, @ChequeNo, @Credit, @Debit, @Narration, @PostDate, @VoucherID,
         @PaymentMode, @Locked, @Name, @Country)

    IF @@ERROR != 0
    BEGIN
        ROLLBACK TRAN;
        THROW 99999, 'An error has occurred inserting data into the table.', 1;
        RETURN 99999
    END
    ELSE
    BEGIN
        COMMIT TRAN
        -- FIX: @@IDENTITY -> SCOPE_IDENTITY()
        SET @memberFeeID = SCOPE_IDENTITY()

        IF @Locked = '1'
        BEGIN
            BEGIN TRY
                EXEC sp_tb_member_InsertInTableForReceiptVoucher @MemberID = @memberID, @memberFeeID = @memberFeeID
                EXEC sp_tb_Member_CreateReceiptVoucher @MemberID = @memberID, @memberFeeID = @memberFeeID, @CompanyID = @CompanyId   -- creates the voucher AND posts it to the ledger
            END TRY
            BEGIN CATCH
                -- a receipt must not stay "locked" without its ledger entry: it goes back to unlocked and the reason is shown
                DECLARE @postErr nvarchar(2000) = ERROR_MESSAGE();
                DELETE FROM tb_Member_Payment_Acc_Det WHERE MemberFeeID = @memberFeeID;
                UPDATE tb_member_monthly_fee SET Locked = '0', VoucherID = '' WHERE memberFeeID = @memberFeeID;
                ;THROW 50010, @postErr, 1;
            END CATCH
        END

        SELECT @memberFeeID
        RETURN 0
    END
END
GO

ALTER PROCEDURE [dbo].[sp_tb_member_monthly_fee_upd]
(
     @memberFeeID       varchar(500) = NULL
    ,@AccountID         varchar(500) = NULL
    ,@TransType         varchar(500) = NULL
    ,@SupportID         varchar(500) = NULL
    ,@memberID          varchar(500) = NULL
    ,@FeeSlabID         varchar(500) = NULL
    ,@MonthID           varchar(500) = NULL
    ,@TransDate         varchar(500) = NULL
    ,@ChequeDate        varchar(500) = NULL
    ,@ChequeNo          varchar(500) = NULL
    ,@Credit            varchar(500) = NULL
    ,@Debit             varchar(500) = NULL
    ,@Narration         varchar(500) = NULL
    ,@PostDate          varchar(500) = NULL
    ,@VoucherID         varchar(500) = NULL
    ,@PaymentMode       varchar(100) = NULL
    ,@Locked            varchar(100) = NULL
    ,@CompanyId         varchar(100) = NULL
)
AS
BEGIN
    DECLARE @errornumber int, @errormessage varchar(255), @dbaction varchar(255), @rtn int
    SELECT @dbaction = 'update'

    EXEC @rtn = sp_tb_member_monthly_fee_chk
          @dbaction     = @dbaction
        , @memberFeeID  = @memberFeeID
        , @AccountID    = @AccountID
        , @TransType    = @TransType
        , @memberID     = @memberID
        , @FeeSlabID    = @FeeSlabID
        , @MonthID      = @MonthID
        , @TransDate    = @TransDate
        , @ChequeDate   = @ChequeDate
        , @ChequeNo     = @ChequeNo
        , @Credit       = @Credit
        , @Debit        = @Debit
        , @Narration    = @Narration
        , @PostDate     = @PostDate
        , @VoucherID    = @VoucherID

    IF @rtn != 0
    BEGIN
        RETURN @rtn
    END

    BEGIN TRAN

    -- FIX: the original deleted from tb_Member_Payment_Acc_Det with NO WHERE
    -- clause at all (wiping the entire table on every update, for every
    -- member). Scoped here to only this fee record's own detail rows, which
    -- is what the surrounding rebuild logic actually seems to intend.
    DELETE FROM tb_Member_Payment_Acc_Det WHERE MemberFeeID = @memberFeeID

    UPDATE tb_member_monthly_fee SET
        AccountID   = @AccountID,
        TransType   = @TransType,
        SupportID   = @SupportID,
        memberID    = @memberID,
        FeeSlabID   = @FeeSlabID,
        MonthID     = @MonthID,
        TransDate   = @TransDate,
        ChequeDate  = @ChequeDate,
        ChequeNo    = @ChequeNo,
        Credit      = @Credit,
        Debit       = @Debit,
        Narration   = @Narration,
        PostDate    = @PostDate,
        VoucherID   = @VoucherID,
        PaymentMode = @PaymentMode,
        Locked      = @Locked
    WHERE memberFeeID = @memberFeeID

    IF @@ERROR != 0
    BEGIN
        ROLLBACK TRAN;
        THROW 99999, 'An error has occurred updating data into the tb_member_monthly_fee', 1;
        RETURN 99999
    END
    ELSE
    BEGIN
        COMMIT TRAN

        IF @Locked = '1'
        BEGIN
            BEGIN TRY
                EXEC sp_tb_member_InsertInTableForReceiptVoucher @MemberID = @memberID, @memberFeeID = @memberFeeID
                EXEC sp_tb_Member_CreateReceiptVoucher @MemberID = @memberID, @memberFeeID = @memberFeeID, @CompanyID = @CompanyID   -- creates the voucher AND posts it to the ledger
            END TRY
            BEGIN CATCH
                -- a receipt must not stay "locked" without its ledger entry: it goes back to unlocked and the reason is shown
                DECLARE @postErr nvarchar(2000) = ERROR_MESSAGE();
                DELETE FROM tb_Member_Payment_Acc_Det WHERE MemberFeeID = @memberFeeID;
                UPDATE tb_member_monthly_fee SET Locked = '0', VoucherID = '' WHERE memberFeeID = @memberFeeID;
                ;THROW 50010, @postErr, 1;
            END CATCH
        END
    END

    RETURN 0
END
GO

/* ---------------------------------------------------------------- 5. Accounts Ledger: member / nature filters (patched copy of AccountLedger) */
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
    @HoldPayment        VARCHAR(100)  = NULL,
    @MemberId           VARCHAR(20)   = NULL,   -- tag filter: member (Account_Transaction.MemberId)
    @NatureId           VARCHAR(20)   = NULL    -- tag filter: nature of the receipt (tb_member_support_mst.SupportId)
)
AS
BEGIN
    SET NOCOUNT ON;

    -- tag filters (member / nature of payment): blank or 0 = no filter. With a tag filter the opening balance only counts the tagged
    -- transactions of the year before the period (the fiscal-year opening balance belongs to the account, not to a member).
    IF ISNULL(@MemberId, '') IN ('', '0') SET @MemberId = NULL;
    IF ISNULL(@NatureId, '') IN ('', '0') SET @NatureId = NULL;
    DECLARE @TagOn bit = CASE WHEN @MemberId IS NOT NULL OR @NatureId IS NOT NULL THEN 1 ELSE 0 END;
 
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
           AND (@MemberId IS NULL OR a.MemberId = CONVERT(int, @MemberId))
           AND (@NatureId IS NULL OR a.NatureId = CONVERT(int, @NatureId))
    LEFT JOIN FiscalYearOB fy
           ON  fy.AccountID    = am.AccountID
           AND fy.FiscalYearId = @FYId
           AND @TagOn = 0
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
      AND  (@MemberId IS NULL OR t.MemberId = CONVERT(int, @MemberId))
      AND  (@NatureId IS NULL OR t.NatureId = CONVERT(int, @NatureId))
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

/* ---------------------------------------------------------------- 6. tag the receipts that are already in the ledger (old vouchers) */
UPDATE t
SET t.MemberId = f.memberID, t.MemberShipNo = mm.MemberShipNo, t.NatureId = s.SupportId, t.NatureName = s.SupportName
FROM dbo.Account_Transaction t
JOIN dbo.Account_VoucherEMaster v ON v.VoucherId = t.VoucherId AND v.VoucherType = 'RV'
JOIN dbo.tb_member_monthly_fee f ON f.VoucherID = CONVERT(varchar(30), t.VoucherId) AND f.Credit > 0
LEFT JOIN dbo.tb_member_mst mm ON mm.memberId = f.memberID
LEFT JOIN dbo.tb_member_support_mst s ON s.SupportType = f.TransType AND s.SupportId = f.SupportId
WHERE t.MemberId IS NULL AND t.NatureId IS NULL;

UPDATE v
SET v.MemberId = f.memberID, v.NatureId = s.SupportId
FROM dbo.Account_VoucherEMaster v
JOIN dbo.tb_member_monthly_fee f ON f.VoucherID = CONVERT(varchar(30), v.VoucherId) AND f.Credit > 0
LEFT JOIN dbo.tb_member_support_mst s ON s.SupportType = f.TransType AND s.SupportId = f.SupportId
WHERE v.VoucherType = 'RV' AND v.MemberId IS NULL AND v.NatureId IS NULL;
GO

/* ---------------------------------------------------------------- 7. post the receipts that were locked before this change and never reached the ledger */
DECLARE @v bigint, @co varchar(100), @ok int = 0, @bad int = 0;
DECLARE c CURSOR LOCAL FAST_FORWARD FOR
    SELECT v.VoucherId, CONVERT(varchar(20), v.CompanyId)
    FROM dbo.Account_VoucherEMaster v
    JOIN dbo.tb_member_monthly_fee f ON f.VoucherID = CONVERT(varchar(30), v.VoucherId)
    WHERE f.Locked = '1' AND f.Credit > 0 AND v.VoucherType = 'RV'
      AND NOT EXISTS (SELECT 1 FROM dbo.Account_Transaction t WHERE t.VoucherId = v.VoucherId);
OPEN c;
FETCH NEXT FROM c INTO @v, @co;
WHILE @@FETCH_STATUS = 0
BEGIN
    BEGIN TRY
        EXEC dbo.sp_tb_Member_PostReceiptVoucher @VoucherId = @v, @CompanyID = @co;
        SET @ok = @ok + 1;
    END TRY
    BEGIN CATCH
        SET @bad = @bad + 1;
        PRINT 'Voucher ' + CONVERT(varchar(30), @v) + ' NOT posted: ' + ERROR_MESSAGE();
    END CATCH
    FETCH NEXT FROM c INTO @v, @co;
END
CLOSE c; DEALLOCATE c;
PRINT 'Old locked receipts posted to the ledger: ' + CONVERT(varchar(10), @ok) + ', could not be posted: ' + CONVERT(varchar(10), @bad);
GO

/* ---------------------------------------------------------------- check */
SELECT 'locked receipts with a voucher' AS k, COUNT(*) AS n FROM dbo.tb_member_monthly_fee f
  JOIN dbo.Account_VoucherEMaster v ON CONVERT(varchar(30), v.VoucherId) = f.VoucherID WHERE f.Locked = '1' AND f.Credit > 0
UNION ALL SELECT '  of them in the ledger (Account_Transaction)', COUNT(DISTINCT f.memberFeeID) FROM dbo.tb_member_monthly_fee f
  JOIN dbo.Account_Transaction t ON CONVERT(varchar(30), t.VoucherId) = f.VoucherID WHERE f.Locked = '1' AND f.Credit > 0
UNION ALL SELECT 'ledger lines carrying a member / nature tag', COUNT(*) FROM dbo.Account_Transaction WHERE NatureId IS NOT NULL
UNION ALL SELECT 'locked receipts with NO voucher (old, not touched)', COUNT(*) FROM dbo.tb_member_monthly_fee f
  WHERE f.Locked = '1' AND f.Credit > 0 AND NOT EXISTS (SELECT 1 FROM dbo.Account_VoucherEMaster v WHERE CONVERT(varchar(30), v.VoucherId) = f.VoucherID);
GO

SET NOEXEC OFF;
GO

