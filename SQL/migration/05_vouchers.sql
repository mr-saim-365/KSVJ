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
