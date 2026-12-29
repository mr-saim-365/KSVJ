/* ==========================================================================
   Vouchers List screen (Accounts -> Vouchers List)
   Run once on the website database (KSVJClone). Safe to run again.
   Adds dbo.Account_Voucher_List. The old list procedure (Account_VoucherESearch1) cannot be used here: it is cut to
   100 rows, ignores the dates and needs objects that do not exist in KSVJClone (JobDoc, GetChequeByVoucher).
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.Account_Voucher_List', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.Account_Voucher_List AS RETURN 0');
GO

ALTER PROCEDURE dbo.Account_Voucher_List
(
     @CompanyID   VARCHAR(100) = NULL
    ,@VoucherId   VARCHAR(50)  = NULL      -- part of the voucher number
    ,@VoucherType VARCHAR(10)  = NULL      -- PV / RV / JV ..., blank = all
    ,@ChequeNo    VARCHAR(50)  = NULL      -- part of the cheque number
    ,@DateFrom    DATETIME     = NULL
    ,@DateTo      DATETIME     = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    SET @VoucherId   = NULLIF(LTRIM(RTRIM(@VoucherId)), '');
    SET @VoucherType = NULLIF(LTRIM(RTRIM(@VoucherType)), '');
    SET @ChequeNo    = NULLIF(LTRIM(RTRIM(@ChequeNo)), '');
    SET @DateTo      = DATEADD(DAY, 1, CONVERT(date, @DateTo));      -- the whole last day

    SELECT  m.VoucherId
           ,m.VoucherType
           ,m.VoucherDate
           ,Narration    = ISNULL(m.Narration, ISNULL((SELECT TOP 1 d.Narration FROM dbo.Account_VoucherEDetail d WHERE d.VoucherId = m.VoucherId AND d.Narration IS NOT NULL ORDER BY d.VoucherDetailId), ''))
           ,ChequeNo     = ISNULL(NULLIF(m.ChequeNo, ''), (SELECT TOP 1 d.ChequeNo FROM dbo.Account_VoucherEDetail d
                                                           WHERE d.VoucherId = m.VoucherId AND ISNULL(d.ChequeNo, '') <> ''))
           ,DebitCredit  = CASE m.VoucherType WHEN 'PV' THEN t.Debit
                                              WHEN 'RV' THEN t.Credit
                                              ELSE CASE WHEN t.Credit <> 0 THEN t.Credit ELSE t.Debit END END
           ,IsDoc        = 0
           ,IsPost       = ISNULL(m.IsPost, 0)
           ,HoldPayments = CASE WHEN m.HoldPayment = '1' THEN 'Marked Hold' ELSE '' END
    FROM    dbo.Account_VoucherEMaster m
    OUTER APPLY (SELECT Debit  = ROUND(ISNULL(SUM(d.Debit), 0), 2),
                        Credit = ROUND(ISNULL(SUM(d.Credit), 0), 2)
                 FROM dbo.Account_VoucherEDetail d WHERE d.VoucherId = m.VoucherId) t
    WHERE   m.CompanyId = TRY_CONVERT(int, @CompanyID)
      AND   (@VoucherId   IS NULL OR CONVERT(varchar(50), m.VoucherId) LIKE '%' + @VoucherId + '%')
      AND   (@VoucherType IS NULL OR m.VoucherType = @VoucherType)
      AND   (@DateFrom    IS NULL OR m.VoucherDate >= @DateFrom)
      AND   (@DateTo      IS NULL OR m.VoucherDate <  @DateTo)
      AND   (@ChequeNo    IS NULL OR m.ChequeNo LIKE '%' + @ChequeNo + '%'
                                  OR EXISTS (SELECT 1 FROM dbo.Account_VoucherEDetail d
                                             WHERE d.VoucherId = m.VoucherId AND d.ChequeNo LIKE '%' + @ChequeNo + '%'))
    ORDER BY ISNULL(m.IsPost, 0) ASC, m.VoucherDate DESC, m.VoucherId DESC;
END
GO
