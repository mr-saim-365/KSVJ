/* ==========================================================================
   Vouchers: a voucher is never posted when debit and credit are not equal
   Run once on the website database (KSVJClone). Safe to run again.
   Already refused before: Account_Voucher_Save and Account_Voucher_Post refuse a Journal voucher whose total debit and total credit differ.
   Added: a last check inside Account_Voucher_Post for EVERY voucher type (PV, RV, JV): the ledger lines just written
   (Account_Transaction of the voucher) must balance, otherwise the posting is rolled back and the error is shown.
   (The rest of the procedure is unchanged: it is the current one with that check added before the voucher is marked posted.)
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.Account_Voucher_Post', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.Account_Voucher_Post AS RETURN 0');
GO
ALTER PROCEDURE dbo.Account_Voucher_Post
(
     @CompanyID varchar(100) = NULL
    ,@VoucherId bigint       = NULL
    ,@UserId    varchar(50)  = NULL
    ,@Inner     bit          = 0          -- 1 = called by Account_Voucher_Save (no result row, raises the error)
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Company int = TRY_CONVERT(int, @CompanyID), @Type varchar(10), @Post bit, @Fy int, @BankId varchar(50), @Msg varchar(300);

    SELECT @Type = VoucherType, @Post = ISNULL(IsPost, 0), @Fy = FiscalYearId, @BankId = AccountIDNew
    FROM dbo.Account_VoucherEMaster WHERE CompanyId = @Company AND VoucherId = @VoucherId;

    SET @Msg = CASE
        WHEN @Type IS NULL THEN 'The voucher was not found.'
        WHEN @Post = 1 THEN 'The voucher is already posted.'
        WHEN dbo.fnFiscalYearIsOpen(CONVERT(varchar(50), @Company), @Fy) = 0 THEN 'This fiscal year is closed: the voucher cannot be posted.'
        WHEN NOT EXISTS (SELECT 1 FROM dbo.Account_VoucherEDetail WHERE CompanyId = @Company AND VoucherId = @VoucherId) THEN 'The voucher has no lines.'
        WHEN @Type = 'JV' AND (SELECT ROUND(SUM(ISNULL(Debit, 0)) - SUM(ISNULL(Credit, 0)), 2) FROM dbo.Account_VoucherEDetail WHERE VoucherId = @VoucherId) <> 0
            THEN 'Total debit and total credit must be equal.'
        WHEN @Type IN ('PV', 'RV') AND @BankId IS NULL THEN 'The cash / bank account is missing.'
        END;

    IF @Msg IS NOT NULL
    BEGIN
        IF @Inner = 1 THROW 50001, @Msg, 1;
        SELECT 'ERR' AS Result, @Msg AS Message, @VoucherId AS VoucherId; RETURN;
    END

    BEGIN TRY
        BEGIN TRAN;

        INSERT INTO dbo.Account_Transaction
            (CompanyId, VoucherId, VoucherDetailId, TransDate, TransactionDate, FiscalYearId, TransTag, AccountIDNew,
             Narration, ExchangeRate, CurrencyID, CountryId, Debit, Credit, ChequeNo, ChequeDate, PDC, LastUpdateUser, LastUpdateDate)
        SELECT m.CompanyId, m.VoucherId, d.VoucherDetailId, m.TransDate, m.VoucherDate, m.FiscalYearId, m.VoucherType,
               x.AccountId, d.Narration, 1, 1, m.CountryId, x.Debit, x.Credit, d.ChequeNo, d.ChequeDate, 0, @UserId, GETDATE()
        FROM dbo.Account_VoucherEMaster m
        JOIN dbo.Account_VoucherEDetail d ON d.VoucherId = m.VoucherId
        CROSS APPLY (
              SELECT AccountId = d.AccountIDNew, Debit = ISNULL(d.Debit, 0), Credit = ISNULL(d.Credit, 0)
              UNION ALL
              SELECT m.AccountIDNew, ISNULL(d.Credit, 0), ISNULL(d.Debit, 0) WHERE m.VoucherType IN ('PV', 'RV')
        ) x
        WHERE m.VoucherId = @VoucherId AND m.CompanyId = @Company;

        -- safety net for EVERY voucher type: what was just written to the ledger must balance (debit = credit); otherwise nothing is posted
        IF (SELECT ROUND(SUM(ISNULL(Debit, 0)) - SUM(ISNULL(Credit, 0)), 2) FROM dbo.Account_Transaction WHERE CompanyId = @Company AND VoucherId = @VoucherId) <> 0
            THROW 50002, 'Total debit and total credit must be equal: the voucher was not posted.', 1;

        UPDATE dbo.Account_VoucherEMaster
        SET IsPost = 1, LastUpdateOn = GETDATE(), LastUpdateBy = TRY_CONVERT(int, @UserId)
        WHERE VoucherId = @VoucherId AND CompanyId = @Company;

        COMMIT;
        IF @Inner = 0 SELECT 'OK' AS Result, 'Voucher posted.' AS Message, @VoucherId AS VoucherId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SET @Msg = ERROR_MESSAGE();
        IF @Inner = 1 THROW 50001, @Msg, 1;
        SELECT 'ERR', @Msg, @VoucherId;
    END CATCH
END


GO

-- check: unposted vouchers whose lines do not balance (Journal) - they cannot be posted until they are corrected
SELECT m.VoucherId, m.VoucherType, m.VoucherDate, Debit = SUM(ISNULL(d.Debit, 0)), Credit = SUM(ISNULL(d.Credit, 0))
FROM dbo.Account_VoucherEMaster m JOIN dbo.Account_VoucherEDetail d ON d.VoucherId = m.VoucherId
WHERE m.VoucherType = 'JV' AND ISNULL(m.IsPost, 0) = 0
GROUP BY m.VoucherId, m.VoucherType, m.VoucherDate
HAVING ROUND(SUM(ISNULL(d.Debit, 0)) - SUM(ISNULL(d.Credit, 0)), 2) <> 0;
GO

SET NOEXEC OFF;
GO
