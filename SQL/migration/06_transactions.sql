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
