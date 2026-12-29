/* ==========================================================================
   Voucher entry (Accounts -> Vouchers List -> Create Voucher): Payment (PV), Receipt (RV) and Journal (JV) vouchers.
   Run once on the website database (KSVJClone). Safe to run again.

   How a voucher is stored (same as the migrated data):
     Account_VoucherEMaster  one row per voucher (type, date, the cash / bank account for PV and RV, posted flag)
     Account_VoucherEDetail  the lines: PV = debit lines, RV = credit lines, JV = debit and credit lines
   Posting writes Account_Transaction (what the ledger and the reports read):
     PV: every line debits its account, and credits the cash / bank account of the voucher
     RV: every line credits its account, and debits the cash / bank account of the voucher
     JV: every line is posted as it is (total debit must equal total credit)
   A voucher can be changed or deleted only while it is not posted, and only in an OPEN fiscal year.
   Procedures:
     Account_Voucher_Get     one voucher (header, lines)
     Account_Voucher_Save    add / change (lines come as JSON), optionally posts it
     Account_Voucher_Post    post a saved voucher
     Account_Voucher_Unpost  take a posted voucher back to unposted
     Account_Voucher_Delete  delete an unposted voucher
   Every procedure answers with ONE row: Result (OK / ERR), Message, VoucherId.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ----- one voucher ----- */
IF OBJECT_ID('dbo.Account_Voucher_Get', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.Account_Voucher_Get AS RETURN 0');
GO
ALTER PROCEDURE dbo.Account_Voucher_Get
(
     @CompanyID varchar(100) = NULL
    ,@VoucherId bigint       = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  m.VoucherId, m.VoucherType, m.VoucherDate, m.AccountIDNew AS BankAccountId,
            BankAccountTitle = a.AccountTitle, m.CashBAnk AS PayMode, m.Narration, m.InvoiceNo AS Reference,
            IsPost = CONVERT(bit, ISNULL(m.IsPost, 0)), m.FiscalYearId,
            FiscalYearOpen = dbo.fnFiscalYearIsOpen(CONVERT(varchar(50), m.CompanyId), m.FiscalYearId),
            CreatedByName = (SELECT TOP 1 ISNULL(NULLIF(u.FullName, ''), u.UserName) FROM dbo.User_mst u WHERE u.UserId = ISNULL(m.CreatedBy, m.LastUpdateBy))
    FROM    dbo.Account_VoucherEMaster m
    LEFT JOIN dbo.Account_Master1 a ON a.CompanyID = m.CompanyId AND a.AccountID = m.AccountIDNew
    WHERE   m.CompanyId = TRY_CONVERT(int, @CompanyID) AND m.VoucherId = @VoucherId;

    SELECT  d.VoucherDetailId, d.AccountIDNew AS AccountId, AccountTitle = a.AccountTitle, d.Narration,
            ChequeNo = ISNULL(d.ChequeNo, ''), d.ChequeDate,
            Debit = CONVERT(decimal(18, 2), ISNULL(d.Debit, 0)), Credit = CONVERT(decimal(18, 2), ISNULL(d.Credit, 0))
    FROM    dbo.Account_VoucherEDetail d
    LEFT JOIN dbo.Account_Master1 a ON a.CompanyID = d.CompanyId AND a.AccountID = d.AccountIDNew
    WHERE   d.CompanyId = TRY_CONVERT(int, @CompanyID) AND d.VoucherId = @VoucherId
    ORDER BY d.VoucherDetailId;
END
GO

/* ----- post (shared by Save and Post) ----- */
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

/* ----- add / change ----- */
IF OBJECT_ID('dbo.Account_Voucher_Save', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.Account_Voucher_Save AS RETURN 0');
GO
ALTER PROCEDURE dbo.Account_Voucher_Save
(
     @CompanyID    varchar(100)  = NULL
    ,@VoucherId    bigint        = NULL      -- empty / 0 = add
    ,@VoucherType  varchar(10)   = NULL      -- PV / RV / JV (add only)
    ,@VoucherDate  datetime      = NULL
    ,@BankAccountId varchar(50)  = NULL      -- PV / RV: the cash or bank account of the voucher
    ,@PayMode      varchar(20)   = NULL      -- Cash / Bank / Cheque / Online
    ,@Narration    nvarchar(500) = NULL
    ,@Reference    varchar(50)   = NULL
    ,@CountryId    varchar(20)   = NULL
    ,@UserId       varchar(50)   = NULL
    ,@Lines        nvarchar(max) = NULL      -- JSON: [{"account":"1101001","narration":"..","chequeNo":"..","chequeDate":"2026-10-01","debit":0,"credit":0}]
    ,@Post         bit           = 0
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Company int = TRY_CONVERT(int, @CompanyID), @Id bigint = NULLIF(@VoucherId, 0), @Fy int, @Msg varchar(300), @User int = TRY_CONVERT(int, @UserId);
    SET @Narration = NULLIF(LTRIM(RTRIM(ISNULL(@Narration, ''))), '');
    SET @Reference = NULLIF(LTRIM(RTRIM(ISNULL(@Reference, ''))), '');
    SET @BankAccountId = NULLIF(LTRIM(RTRIM(ISNULL(@BankAccountId, ''))), '');

    DECLARE @L TABLE (Seq int IDENTITY(1,1), AccountId varchar(50), Narration nvarchar(500), ChequeNo varchar(50), ChequeDate date, Debit decimal(18,2), Credit decimal(18,2));

    IF ISJSON(@Lines) = 1
        INSERT INTO @L (AccountId, Narration, ChequeNo, ChequeDate, Debit, Credit)
        SELECT LTRIM(RTRIM(account)), NULLIF(LTRIM(RTRIM(narration)), ''), NULLIF(LTRIM(RTRIM(chequeNo)), ''), TRY_CONVERT(date, chequeDate),
               ROUND(ISNULL(debit, 0), 2), ROUND(ISNULL(credit, 0), 2)
        FROM OPENJSON(@Lines) WITH (account varchar(50), narration nvarchar(500), chequeNo varchar(50), chequeDate varchar(20), debit decimal(18,2), credit decimal(18,2));

    /* ----- checks ----- */
    IF @Company IS NULL BEGIN SELECT 'ERR' AS Result, 'Company not found.' AS Message, @Id AS VoucherId; RETURN; END

    IF @Id IS NOT NULL
    BEGIN
        DECLARE @OldPost bit, @OldFy int;
        SELECT @VoucherType = VoucherType, @OldPost = ISNULL(IsPost, 0), @OldFy = FiscalYearId
        FROM dbo.Account_VoucherEMaster WHERE CompanyId = @Company AND VoucherId = @Id;

        IF @VoucherType IS NULL BEGIN SELECT 'ERR', 'The voucher was not found.', @Id; RETURN; END
        IF @OldPost = 1 BEGIN SELECT 'ERR', 'A posted voucher cannot be changed. Unpost it first.', @Id; RETURN; END
        IF dbo.fnFiscalYearIsOpen(CONVERT(varchar(50), @Company), @OldFy) = 0
        BEGIN SELECT 'ERR', 'This fiscal year is closed: the voucher cannot be changed.', @Id; RETURN; END
    END

    IF @VoucherType NOT IN ('PV', 'RV', 'JV') OR @VoucherType IS NULL BEGIN SELECT 'ERR', 'Choose the voucher type (PV, RV or JV).', @Id; RETURN; END
    IF @VoucherDate IS NULL BEGIN SELECT 'ERR', 'Enter the voucher date.', @Id; RETURN; END
    SET @VoucherDate = CONVERT(date, @VoucherDate);

    SELECT @Fy = FiscalYearId FROM dbo.FiscalYear WHERE CompanyID = CONVERT(varchar(100), @Company) AND @VoucherDate BETWEEN StartDate AND EndDate;

    IF @Fy IS NULL BEGIN SELECT 'ERR', 'The date is not inside any fiscal year.', @Id; RETURN; END
    IF dbo.fnFiscalYearIsOpen(CONVERT(varchar(50), @Company), @Fy) = 0
    BEGIN SELECT 'ERR', 'The date belongs to a closed fiscal year: vouchers cannot be added or changed there.', @Id; RETURN; END

    IF @VoucherType IN ('PV', 'RV')
    BEGIN
        IF @BankAccountId IS NULL BEGIN SELECT 'ERR', 'Choose the cash / bank account.', @Id; RETURN; END
        IF NOT EXISTS (SELECT 1 FROM dbo.Account_Master1 WHERE CompanyID = @Company AND AccountID = @BankAccountId AND IsHeadAccount = 'N' AND IsActive = 'Y')
        BEGIN SELECT 'ERR', 'The cash / bank account is not an active transaction account.', @Id; RETURN; END
    END
    ELSE SET @BankAccountId = NULL;

    IF NOT EXISTS (SELECT 1 FROM @L) BEGIN SELECT 'ERR', 'Add at least one line.', @Id; RETURN; END

    SELECT TOP 1 @Msg = 'Line ' + CONVERT(varchar(10), l.Seq) + ': ' + CASE
            WHEN l.AccountId IS NULL OR l.AccountId = '' THEN 'choose the account.'
            WHEN NOT EXISTS (SELECT 1 FROM dbo.Account_Master1 a WHERE a.CompanyID = @Company AND a.AccountID = l.AccountId AND a.IsHeadAccount = 'N' AND a.IsActive = 'Y')
                THEN 'account ' + l.AccountId + ' is not an active transaction account.'
            WHEN l.Debit < 0 OR l.Credit < 0 THEN 'the amount cannot be negative.'
            WHEN l.Debit = 0 AND l.Credit = 0 THEN 'enter the amount.'
            WHEN l.Debit > 0 AND l.Credit > 0 THEN 'enter either a debit or a credit, not both.'
            WHEN @VoucherType = 'PV' AND l.Credit > 0 THEN 'a payment voucher has debit lines only.'
            WHEN @VoucherType = 'RV' AND l.Debit > 0 THEN 'a receipt voucher has credit lines only.'
            WHEN @VoucherType IN ('PV', 'RV') AND l.AccountId = @BankAccountId THEN 'the line account cannot be the cash / bank account itself.'
        END
    FROM @L l
    WHERE l.AccountId IS NULL OR l.AccountId = ''
       OR NOT EXISTS (SELECT 1 FROM dbo.Account_Master1 a WHERE a.CompanyID = @Company AND a.AccountID = l.AccountId AND a.IsHeadAccount = 'N' AND a.IsActive = 'Y')
       OR l.Debit < 0 OR l.Credit < 0 OR (l.Debit = 0 AND l.Credit = 0) OR (l.Debit > 0 AND l.Credit > 0)
       OR (@VoucherType = 'PV' AND l.Credit > 0) OR (@VoucherType = 'RV' AND l.Debit > 0)
       OR (@VoucherType IN ('PV', 'RV') AND l.AccountId = @BankAccountId)
    ORDER BY l.Seq;

    IF @Msg IS NOT NULL BEGIN SELECT 'ERR', @Msg, @Id; RETURN; END

    IF @VoucherType = 'JV' AND (SELECT SUM(Debit) - SUM(Credit) FROM @L) <> 0
    BEGIN SELECT 'ERR', 'Total debit and total credit must be equal.', @Id; RETURN; END

    IF @VoucherType = 'PV' AND EXISTS (
            SELECT 1 FROM @L l JOIN dbo.Account_VoucherEDetail d ON d.ChequeNo = l.ChequeNo AND d.CompanyId = @Company
            JOIN dbo.Account_VoucherEMaster m ON m.VoucherId = d.VoucherId AND m.VoucherType = 'PV' AND m.AccountIDNew = @BankAccountId
            WHERE l.ChequeNo IS NOT NULL AND l.ChequeNo NOT IN ('Cash', 'OnLine', 'Online', 'Adv Adj', '0') AND d.VoucherId <> ISNULL(@Id, 0))
    BEGIN SELECT 'ERR', 'A cheque number on these lines is already used on this bank account.', @Id; RETURN; END

    /* ----- save ----- */
    BEGIN TRY
        BEGIN TRAN;

        IF @Id IS NULL
        BEGIN
            INSERT INTO dbo.Account_VoucherEMaster
                (TransDate, VoucherDate, Narration, AccountId, AccountIDNew, CompanyId, FiscalYearId, CountryId, VoucherType, IsPost,
                 InvoiceNo, Currencyid, ExchangeRate, PDC, CashBAnk, TaxVoucher, HoldPayment, CreatedOn, CreatedBy, LastUpdateOn, LastUpdateBy)
            VALUES
                (GETDATE(), @VoucherDate, @Narration, @BankAccountId, @BankAccountId, @Company, @Fy, TRY_CONVERT(int, @CountryId), @VoucherType, 0,
                 @Reference, '1', 1, 0, @PayMode, 0, 0, GETDATE(), @User, GETDATE(), @User);

            SET @Id = SCOPE_IDENTITY();
        END
        ELSE
        BEGIN
            UPDATE dbo.Account_VoucherEMaster
            SET VoucherDate = @VoucherDate, Narration = @Narration, AccountId = @BankAccountId, AccountIDNew = @BankAccountId, FiscalYearId = @Fy,
                InvoiceNo = @Reference, CashBAnk = @PayMode, LastUpdateOn = GETDATE(), LastUpdateBy = @User
            WHERE VoucherId = @Id AND CompanyId = @Company;

            DELETE FROM dbo.Account_VoucherEDetail WHERE VoucherId = @Id AND CompanyId = @Company;
        END

        INSERT INTO dbo.Account_VoucherEDetail
            (VoucherId, AccountIDNew, Narration, Debit, Credit, CurrencyId, ExchangeRate, ChequeNo, ChequeDate, CompanyId, LastUpdateBy, LastUpdateOn, PDC, DEL)
        SELECT @Id, AccountId, Narration, Debit, Credit, '1', 1, ChequeNo, ChequeDate, @Company, @User, GETDATE(), 0, 0
        FROM @L ORDER BY Seq;

        IF @Post = 1 EXEC dbo.Account_Voucher_Post @CompanyID = @CompanyID, @VoucherId = @Id, @UserId = @UserId, @Inner = 1;

        COMMIT;
        SELECT 'OK' AS Result, CASE WHEN @Post = 1 THEN 'Voucher saved and posted.' ELSE 'Voucher saved.' END AS Message, @Id AS VoucherId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SELECT 'ERR', ERROR_MESSAGE(), CASE WHEN @VoucherId IS NULL OR @VoucherId = 0 THEN NULL ELSE @VoucherId END;
    END CATCH
END
GO

/* ----- unpost ----- */
IF OBJECT_ID('dbo.Account_Voucher_Unpost', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.Account_Voucher_Unpost AS RETURN 0');
GO
ALTER PROCEDURE dbo.Account_Voucher_Unpost
(
     @CompanyID varchar(100) = NULL
    ,@VoucherId bigint       = NULL
    ,@UserId    varchar(50)  = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Company int = TRY_CONVERT(int, @CompanyID), @Post bit, @Fy int, @Found bit = 0;

    SELECT @Found = 1, @Post = ISNULL(IsPost, 0), @Fy = FiscalYearId
    FROM dbo.Account_VoucherEMaster WHERE CompanyId = @Company AND VoucherId = @VoucherId;

    IF @Found = 0 BEGIN SELECT 'ERR' AS Result, 'The voucher was not found.' AS Message, @VoucherId AS VoucherId; RETURN; END
    IF @Post = 0 BEGIN SELECT 'ERR', 'The voucher is not posted.', @VoucherId; RETURN; END
    IF dbo.fnFiscalYearIsOpen(CONVERT(varchar(50), @Company), @Fy) = 0
    BEGIN SELECT 'ERR', 'This fiscal year is closed: the voucher cannot be unposted.', @VoucherId; RETURN; END

    BEGIN TRY
        BEGIN TRAN;
        DELETE FROM dbo.Account_Transaction WHERE VoucherId = @VoucherId AND CompanyId = @Company;
        UPDATE dbo.Account_VoucherEMaster SET IsPost = 0, LastUpdateOn = GETDATE(), LastUpdateBy = TRY_CONVERT(int, @UserId)
        WHERE VoucherId = @VoucherId AND CompanyId = @Company;
        COMMIT;
        SELECT 'OK', 'Voucher unposted.', @VoucherId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SELECT 'ERR', ERROR_MESSAGE(), @VoucherId;
    END CATCH
END
GO

/* ----- delete ----- */
IF OBJECT_ID('dbo.Account_Voucher_Delete', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.Account_Voucher_Delete AS RETURN 0');
GO
ALTER PROCEDURE dbo.Account_Voucher_Delete
(
     @CompanyID varchar(100) = NULL
    ,@VoucherId bigint       = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Company int = TRY_CONVERT(int, @CompanyID), @Post bit, @Fy int, @Found bit = 0;

    SELECT @Found = 1, @Post = ISNULL(IsPost, 0), @Fy = FiscalYearId
    FROM dbo.Account_VoucherEMaster WHERE CompanyId = @Company AND VoucherId = @VoucherId;

    IF @Found = 0 BEGIN SELECT 'ERR' AS Result, 'The voucher was not found.' AS Message, @VoucherId AS VoucherId; RETURN; END
    IF @Post = 1 BEGIN SELECT 'ERR', 'A posted voucher cannot be deleted. Unpost it first.', @VoucherId; RETURN; END
    IF dbo.fnFiscalYearIsOpen(CONVERT(varchar(50), @Company), @Fy) = 0
    BEGIN SELECT 'ERR', 'This fiscal year is closed: the voucher cannot be deleted.', @VoucherId; RETURN; END

    BEGIN TRY
        BEGIN TRAN;
        DELETE FROM dbo.Account_VoucherEDetail WHERE VoucherId = @VoucherId AND CompanyId = @Company;
        DELETE FROM dbo.Account_VoucherEMaster WHERE VoucherId = @VoucherId AND CompanyId = @Company;
        COMMIT;
        SELECT 'OK', 'Voucher deleted.', @VoucherId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SELECT 'ERR', ERROR_MESSAGE(), @VoucherId;
    END CATCH
END
GO
