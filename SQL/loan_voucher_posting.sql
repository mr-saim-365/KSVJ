/* ==========================================================================
   Loan payments and recoveries -> voucher, posted to the ledger automatically
   Run once on the website database (KSVJClone), AFTER loan_receivable_account.sql. Safe to run again. BACK UP FIRST.

   From the START DATE (tb_loan_posting_setting, 01-Jan-2027) every entry saved on Loan Payment / Recovery makes one posted voucher:
       loan paid, cash / bank          PV   Dr loan account of the borrower   Cr cash / bank
       recovery received, cash / bank  RV   Dr cash / bank                    Cr loan account of the borrower
       adjustment (no cash)            JV   the loan account against the account chosen on the form
   The entry and its voucher are saved together: both or nothing.
   Entries dated before the start date never get a voucher (their vouchers were made by hand on Voucher Entry), and an entry
   cannot be moved over the start date by changing its date.

   Adds: table tb_loan_posting_setting, tb_member_loan_payment.ContraAccountID / .IsAdjustment,
         procedures sp_Loan_Payment_Save / sp_Loan_Payment_Info; sp_Loan_Account_Link refuses another account once vouchers exist.
   This script itself writes no voucher and changes no loan entry.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH('dbo.tb_member_loan_det', 'LoanAccountID') IS NULL OR OBJECT_ID('dbo.tb_loan_account_head', 'U') IS NULL
   OR OBJECT_ID('dbo.Account_Voucher_Post', 'P') IS NULL
BEGIN
    RAISERROR('Nothing was changed: run loan_receivable_account.sql first (and vouchers_entry.sql must be installed).', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---- 1 start date ---- */
IF OBJECT_ID('dbo.tb_loan_posting_setting', 'U') IS NULL
CREATE TABLE dbo.tb_loan_posting_setting
(
     CompanyID varchar(20) NOT NULL CONSTRAINT PK_tb_loan_posting_setting PRIMARY KEY
    ,StartDate date        NOT NULL
);
GO
INSERT INTO dbo.tb_loan_posting_setting (CompanyID, StartDate)
SELECT DISTINCT h.CompanyID, '20270101' FROM dbo.tb_loan_account_head h
WHERE NOT EXISTS (SELECT 1 FROM dbo.tb_loan_posting_setting s WHERE s.CompanyID = h.CompanyID);
GO

/* ---- 2 the other side of the entry ---- */
IF COL_LENGTH('dbo.tb_member_loan_payment', 'ContraAccountID') IS NULL ALTER TABLE dbo.tb_member_loan_payment ADD ContraAccountID varchar(50) NULL;
IF COL_LENGTH('dbo.tb_member_loan_payment', 'IsAdjustment') IS NULL    ALTER TABLE dbo.tb_member_loan_payment ADD IsAdjustment bit NULL;
GO

/* ---- 3 save one entry (add: @LoanPaymentID 0) with its voucher. Answers Result (OK / ERR), Message, LoanPaymentID, VoucherId ---- */
IF OBJECT_ID('dbo.sp_Loan_Payment_Save', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Loan_Payment_Save AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Loan_Payment_Save
(
     @CompanyID       varchar(20)
    ,@LoanPaymentID   int            = 0
    ,@LoanApprovalID  int
    ,@TransDate       date
    ,@IsReceipt       bit                       -- 1 = received from the borrower, 0 = paid to the borrower
    ,@IsAdjustment    bit            = 0        -- 1 = journal voucher, no cash
    ,@Amount          decimal(18,2)
    ,@ContraAccountID varchar(50)    = NULL     -- cash / bank account, or the account of the adjustment
    ,@ChequeNo        varchar(50)    = NULL
    ,@ChequeDate      date           = NULL
    ,@Remarks         nvarchar(500)  = NULL
    ,@UserId          varchar(50)    = NULL
    ,@CountryId       varchar(20)    = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Company int = TRY_CONVERT(int, @CompanyID), @User int = TRY_CONVERT(int, @UserId), @Msg nvarchar(400), @Start date, @Post bit = 0,
            @Found bit = 0, @MemberID int, @Approved decimal(18,2), @LoanAcc varchar(50), @LoanTitle varchar(200),
            @OldFound bit = 0, @OldDate date, @OldCredit decimal(18,2) = 0, @V bigint, @OldFy int, @VFound bit = 0,
            @Paid decimal(18,2), @Received decimal(18,2), @Fy int, @Type varchar(2), @Bank varchar(50), @Mode varchar(20), @Narr nvarchar(500), @IsBank bit;

    SET @LoanPaymentID   = ISNULL(@LoanPaymentID, 0);
    SET @IsAdjustment    = ISNULL(@IsAdjustment, 0);
    SET @ContraAccountID = NULLIF(LTRIM(RTRIM(ISNULL(@ContraAccountID, ''))), '');
    SET @ChequeNo        = NULLIF(LTRIM(RTRIM(ISNULL(@ChequeNo, ''))), '');
    SET @Remarks         = LTRIM(RTRIM(ISNULL(@Remarks, '')));

    BEGIN TRY
        IF @TransDate IS NULL             THROW 50100, 'Enter the date.', 1;
        IF ISNULL(@Amount, 0) <= 0        THROW 50100, 'Enter the amount.', 1;
        IF @IsReceipt IS NULL             THROW 50100, 'Payment or receipt is missing.', 1;

        BEGIN TRAN;

        -- the loan is locked: two users cannot pay out / receive the same loan at the same moment
        SELECT @Found = 1, @MemberID = MemberID, @Approved = ISNULL(ApprovedAmount, 0), @LoanAcc = NULLIF(LoanAccountID, '')
        FROM dbo.tb_member_loan_det WITH (UPDLOCK, HOLDLOCK)
        WHERE LoanApprovalID = @LoanApprovalID AND CONVERT(varchar(20), CompanyID) = @CompanyID;
        IF @Found = 0 THROW 50100, 'The loan was not found.', 1;

        SELECT @Start = StartDate FROM dbo.tb_loan_posting_setting WHERE CompanyID = @CompanyID;
        IF @Start IS NOT NULL AND @TransDate >= @Start SET @Post = 1;

        IF @LoanPaymentID <> 0
        BEGIN
            SELECT @OldFound = 1, @OldDate = CONVERT(date, TransDate), @OldCredit = ISNULL(Credit, 0),
                   @V = NULLIF(TRY_CONVERT(bigint, NULLIF(CONVERT(varchar(50), VoucherId), '')), 0)
            FROM dbo.tb_member_loan_payment WITH (UPDLOCK)
            WHERE LoanPaymentID = @LoanPaymentID AND LoanApprovalID = @LoanApprovalID;
            IF @OldFound = 0 THROW 50100, 'This entry does not exist any more.', 1;

            IF @Start IS NOT NULL AND ((@Post = 1 AND ISNULL(@OldDate, '19000101') < @Start) OR (@Post = 0 AND @OldDate >= @Start))
            BEGIN
                SET @Msg = 'The date cannot be moved over ' + CONVERT(varchar(11), @Start, 106)
                         + ': entries before that day have their voucher made by hand, entries from that day get it automatically.';
                THROW 50100, @Msg, 1;
            END
        END

        /* amounts, without this entry itself */
        SELECT @Paid = ISNULL(SUM(ISNULL(Credit, 0)), 0), @Received = ISNULL(SUM(ISNULL(Debit, 0)), 0)
        FROM dbo.tb_member_loan_payment WHERE LoanApprovalID = @LoanApprovalID AND LoanPaymentID <> @LoanPaymentID;

        IF @IsReceipt = 0 AND @Paid + @Amount > @Approved
            THROW 50100, 'The total paid would be more than the approved amount.', 1;
        IF @IsReceipt = 1 AND @Received + @Amount > @Paid
            THROW 50100, 'The total received would be more than the amount paid to the borrower.', 1;
        IF @IsReceipt = 0 AND @LoanPaymentID <> 0 AND @Amount < @OldCredit AND @Received > @Paid + @Amount
            THROW 50100, 'The amount paid would be less than what the borrower has already returned.', 1;

        IF @Post = 1
        BEGIN
            /* accounts */
            SELECT @LoanTitle = AccountTitle FROM dbo.Account_Master1
            WHERE CompanyID = @Company AND AccountID = @LoanAcc AND IsHeadAccount = 'N' AND IsActive = 'Y';
            IF @LoanTitle IS NULL
                THROW 50100, 'This loan has no active receivable account. Set it first: Loan Register, Edit, Receivable account.', 1;

            IF @ContraAccountID IS NULL
            BEGIN
                SET @Msg = CASE WHEN @IsAdjustment = 1 THEN 'Choose the account to adjust against.' ELSE 'Choose the cash / bank account.' END;
                THROW 50100, @Msg, 1;
            END
            IF NOT EXISTS (SELECT 1 FROM dbo.Account_Master1 WHERE CompanyID = @Company AND AccountID = @ContraAccountID AND IsHeadAccount = 'N' AND IsActive = 'Y')
                THROW 50100, 'The chosen account is not an active transaction account.', 1;
            IF @ContraAccountID = @LoanAcc
                THROW 50100, 'The chosen account is the loan account itself.', 1;

            SET @IsBank = CASE WHEN @ContraAccountID LIKE '1306%' OR @ContraAccountID LIKE '1307%' THEN 1 ELSE 0 END;   -- same rule as Voucher Entry
            IF @IsAdjustment = 0 AND @IsBank = 0 THROW 50100, 'Choose a cash or bank account.', 1;
            IF @IsAdjustment = 1 AND @IsBank = 1 THROW 50100, 'An adjustment is without cash: choose Cash / Bank instead of Adjustment.', 1;

            /* fiscal year of the new date, and of the voucher that is changed */
            SELECT @Fy = FiscalYearId FROM dbo.FiscalYear WHERE CompanyID = CONVERT(varchar(100), @Company) AND @TransDate BETWEEN StartDate AND EndDate;
            IF @Fy IS NULL THROW 50100, 'The date is not inside any fiscal year.', 1;
            IF dbo.fnFiscalYearIsOpen(CONVERT(varchar(50), @Company), @Fy) = 0 THROW 50100, 'The date belongs to a closed fiscal year.', 1;

            IF @V IS NOT NULL
            BEGIN
                SELECT @VFound = 1, @OldFy = FiscalYearId FROM dbo.Account_VoucherEMaster WHERE CompanyId = @Company AND VoucherId = @V;
                IF @VFound = 0 SET @V = NULL;
                ELSE IF dbo.fnFiscalYearIsOpen(CONVERT(varchar(50), @Company), @OldFy) = 0
                    THROW 50100, 'The voucher of this entry belongs to a closed fiscal year: it cannot be changed.', 1;
            END

            SET @Type = CASE WHEN @IsAdjustment = 1 THEN 'JV' WHEN @IsReceipt = 1 THEN 'RV' ELSE 'PV' END;
            SET @Bank = CASE WHEN @IsAdjustment = 1 THEN NULL ELSE @ContraAccountID END;
            SET @Mode = CASE WHEN @IsAdjustment = 1 THEN NULL WHEN @ContraAccountID LIKE '1306%' THEN 'Cash' WHEN @ChequeNo IS NOT NULL THEN 'Cheque' ELSE 'Bank' END;

            IF @Type = 'PV' AND @ChequeNo IS NOT NULL AND @ChequeNo NOT IN ('Cash', 'OnLine', 'Online', 'Adv Adj', '0') AND EXISTS (
                    SELECT 1 FROM dbo.Account_VoucherEDetail d
                    JOIN dbo.Account_VoucherEMaster m ON m.VoucherId = d.VoucherId AND m.VoucherType = 'PV' AND m.AccountIDNew = @Bank
                    WHERE d.CompanyId = @Company AND d.ChequeNo = @ChequeNo AND d.VoucherId <> ISNULL(@V, 0))
                THROW 50100, 'This cheque number is already used on this bank account.', 1;
        END

        /* ---- the loan entry ---- */
        IF @LoanPaymentID = 0
        BEGIN
            INSERT INTO dbo.tb_member_loan_payment (MemberID, LoanApprovalID, TransDate, Post, Debit, Credit, ChequeNo, ChequeDate, Remarks)
            VALUES (@MemberID, @LoanApprovalID, @TransDate, 1, CASE WHEN @IsReceipt = 1 THEN @Amount ELSE 0 END, CASE WHEN @IsReceipt = 1 THEN 0 ELSE @Amount END,
                    @ChequeNo, @ChequeDate, @Remarks);
            SET @LoanPaymentID = SCOPE_IDENTITY();
        END
        ELSE
            UPDATE dbo.tb_member_loan_payment
            SET MemberID = @MemberID, TransDate = @TransDate, Post = 1, Debit = CASE WHEN @IsReceipt = 1 THEN @Amount ELSE 0 END,
                Credit = CASE WHEN @IsReceipt = 1 THEN 0 ELSE @Amount END, ChequeNo = @ChequeNo, ChequeDate = @ChequeDate, Remarks = @Remarks
            WHERE LoanPaymentID = @LoanPaymentID;

        /* ---- its voucher ---- */
        IF @Post = 1
        BEGIN
            SET @Narr = LEFT(CASE WHEN @IsReceipt = 1 THEN N'Loan recovery - ' ELSE N'Loan paid - ' END + @LoanTitle
                             + CASE WHEN @Remarks <> '' THEN N' - ' + @Remarks ELSE N'' END, 500);

            IF @V IS NULL
            BEGIN
                INSERT INTO dbo.Account_VoucherEMaster
                    (TransDate, VoucherDate, Narration, AccountId, AccountIDNew, CompanyId, FiscalYearId, CountryId, VoucherType, IsPost,
                     InvoiceNo, Currencyid, ExchangeRate, PDC, CashBAnk, TaxVoucher, HoldPayment, CreatedOn, CreatedBy, LastUpdateOn, LastUpdateBy)
                VALUES
                    (GETDATE(), @TransDate, @Narr, @Bank, @Bank, @Company, @Fy, TRY_CONVERT(int, @CountryId), @Type, 0,
                     'LOAN-' + CONVERT(varchar(20), @LoanPaymentID), '1', 1, 0, @Mode, 0, 0, GETDATE(), @User, GETDATE(), @User);
                SET @V = SCOPE_IDENTITY();
            END
            ELSE
            BEGIN
                DELETE FROM dbo.Account_Transaction    WHERE VoucherId = @V AND CompanyId = @Company;
                DELETE FROM dbo.Account_VoucherEDetail WHERE VoucherId = @V AND CompanyId = @Company;
                UPDATE dbo.Account_VoucherEMaster
                SET VoucherDate = @TransDate, Narration = @Narr, AccountId = @Bank, AccountIDNew = @Bank, FiscalYearId = @Fy, VoucherType = @Type,
                    CashBAnk = @Mode, IsPost = 0, LastUpdateOn = GETDATE(), LastUpdateBy = @User
                WHERE VoucherId = @V AND CompanyId = @Company;
            END

            -- PV / RV: one line on the loan account (posting adds the cash / bank side). JV: both lines.
            INSERT INTO dbo.Account_VoucherEDetail
                (VoucherId, AccountIDNew, Narration, Debit, Credit, CurrencyId, ExchangeRate, ChequeNo, ChequeDate, CompanyId, LastUpdateBy, LastUpdateOn, PDC, DEL)
            SELECT @V, x.AccountId, @Narr, x.Debit, x.Credit, '1', 1, @ChequeNo, @ChequeDate, @Company, @User, GETDATE(), 0, 0
            FROM (SELECT Seq = 1, AccountId = @LoanAcc, Debit = CASE WHEN @IsReceipt = 1 THEN 0 ELSE @Amount END, Credit = CASE WHEN @IsReceipt = 1 THEN @Amount ELSE 0 END
                  UNION ALL
                  SELECT 2, @ContraAccountID, CASE WHEN @IsReceipt = 1 THEN @Amount ELSE 0 END, CASE WHEN @IsReceipt = 1 THEN 0 ELSE @Amount END
                  WHERE @IsAdjustment = 1) x
            ORDER BY x.Seq;

            EXEC dbo.Account_Voucher_Post @CompanyID = @CompanyID, @VoucherId = @V, @UserId = @UserId, @Inner = 1;

            UPDATE dbo.tb_member_loan_payment SET VoucherId = @V, ContraAccountID = @ContraAccountID, IsAdjustment = @IsAdjustment
            WHERE LoanPaymentID = @LoanPaymentID;
        END

        COMMIT;

        SELECT Result = 'OK',
               Message = CASE WHEN @Post = 1 THEN 'Saved. Voucher ' + @Type + ' ' + CONVERT(varchar(20), @V) + ' is posted.'
                              WHEN @Start IS NULL THEN 'Saved. No voucher: the start date of the posting is not set.'
                              ELSE 'Saved. No voucher: the date is before ' + CONVERT(varchar(11), @Start, 106) + '.' END,
               LoanPaymentID = @LoanPaymentID, VoucherId = @V;
    END TRY
    BEGIN CATCH
        SET @Msg = ERROR_MESSAGE();
        IF @@TRANCOUNT > 0 ROLLBACK;
        SELECT Result = 'ERR', Message = @Msg, LoanPaymentID = @LoanPaymentID, VoucherId = CONVERT(bigint, NULL);
    END CATCH
END
GO

/* ---- 4 what the page needs: 1 = start date and account of the loan, 2 = the voucher side of every entry ---- */
IF OBJECT_ID('dbo.sp_Loan_Payment_Info', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Loan_Payment_Info AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Loan_Payment_Info
(
     @CompanyID      varchar(20)
    ,@LoanApprovalID int
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT StartDate = (SELECT s.StartDate FROM dbo.tb_loan_posting_setting s WHERE s.CompanyID = @CompanyID), a.AccountID, a.AccountTitle
    FROM dbo.tb_member_loan_det d
    LEFT JOIN dbo.Account_Master1 a ON a.AccountID = d.LoanAccountID AND CONVERT(varchar(20), a.CompanyID) = @CompanyID AND a.IsHeadAccount = 'N' AND a.IsActive = 'Y'
    WHERE d.LoanApprovalID = @LoanApprovalID AND CONVERT(varchar(20), d.CompanyID) = @CompanyID;

    SELECT p.LoanPaymentID, p.TransDate, VoucherId = m.VoucherId, m.VoucherType,
           ContraAccountID = ISNULL(p.ContraAccountID, ''), IsAdjustment = ISNULL(p.IsAdjustment, 0)
    FROM dbo.tb_member_loan_payment p
    JOIN dbo.tb_member_loan_det d ON d.LoanApprovalID = p.LoanApprovalID AND CONVERT(varchar(20), d.CompanyID) = @CompanyID
    LEFT JOIN dbo.Account_VoucherEMaster m ON m.VoucherId = TRY_CONVERT(bigint, NULLIF(CONVERT(varchar(50), p.VoucherId), '')) AND CONVERT(varchar(20), m.CompanyId) = @CompanyID
    WHERE p.LoanApprovalID = @LoanApprovalID;
END
GO

/* ---- 5 link a loan to an account: refused once its vouchers are on another account ---- */
ALTER PROCEDURE dbo.sp_Loan_Account_Link
(
     @CompanyID      varchar(20)
    ,@LoanApprovalID int
    ,@AccountID      varchar(50)
)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Account_Master1 a
                   JOIN dbo.tb_loan_account_head h ON h.CompanyID = CONVERT(varchar(20), a.CompanyID) AND a.IsChildOf = h.HeadAccountID
                   WHERE CONVERT(varchar(20), a.CompanyID) = @CompanyID AND a.AccountID = @AccountID AND a.IsHeadAccount = 'N')
    BEGIN
        RAISERROR('The chosen account is not a transaction account of the loan groups.', 16, 1);
        RETURN 1;
    END

    IF EXISTS (SELECT 1 FROM dbo.tb_member_loan_det d
               JOIN dbo.tb_member_loan_payment p ON p.LoanApprovalID = d.LoanApprovalID
               JOIN dbo.Account_VoucherEMaster m ON m.VoucherId = TRY_CONVERT(bigint, NULLIF(CONVERT(varchar(50), p.VoucherId), ''))
               WHERE d.LoanApprovalID = @LoanApprovalID AND CONVERT(varchar(20), d.CompanyID) = @CompanyID AND ISNULL(d.LoanAccountID, '') <> @AccountID)
    BEGIN
        RAISERROR('This loan already has vouchers on its account, so the account cannot be changed.', 16, 1);
        RETURN 1;
    END

    UPDATE dbo.tb_member_loan_det SET LoanAccountID = @AccountID, LoanAccountOld = 0
    WHERE LoanApprovalID = @LoanApprovalID AND CONVERT(varchar(20), CompanyID) = @CompanyID;

    IF @@ROWCOUNT = 0
    BEGIN
        RAISERROR('The loan was not found.', 16, 1);
        RETURN 1;
    END
END
GO

-- check 1: the start date
SELECT CompanyID, StartDate FROM dbo.tb_loan_posting_setting;

-- check 2: running loans that still have no account: link them before the start date (Loan Register -> Edit -> Receivable account)
SELECT d.LoanSerialNo, Borrower = COALESCE(NULLIF(d.BorrowerName, ''), m.MemberName), d.LoanCategory,
       Balance = SUM(ISNULL(p.Credit, 0)) - SUM(ISNULL(p.Debit, 0))
FROM dbo.tb_member_loan_det d
JOIN dbo.tb_member_loan_payment p ON p.LoanApprovalID = d.LoanApprovalID
LEFT JOIN dbo.tb_member_mst m ON m.memberId = d.MemberID
WHERE NULLIF(d.LoanAccountID, '') IS NULL
GROUP BY d.LoanSerialNo, COALESCE(NULLIF(d.BorrowerName, ''), m.MemberName), d.LoanCategory
HAVING SUM(ISNULL(p.Credit, 0)) - SUM(ISNULL(p.Debit, 0)) > 0
ORDER BY d.LoanSerialNo;

-- check 3: entries dated on / after the start date without a voucher (must be empty)
SELECT p.LoanPaymentID, p.LoanApprovalID, p.TransDate, p.Credit, p.Debit
FROM dbo.tb_member_loan_payment p JOIN dbo.tb_member_loan_det d ON d.LoanApprovalID = p.LoanApprovalID
JOIN dbo.tb_loan_posting_setting s ON s.CompanyID = CONVERT(varchar(20), d.CompanyID)
WHERE p.TransDate >= s.StartDate AND ISNULL(CONVERT(varchar(50), p.VoucherId), '') IN ('', '0');
GO

SET NOEXEC OFF;
GO
