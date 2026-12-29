/* ==========================================================================
   Member Ledger: voucher / posted-to-ledger status of every receipt row
   Run once on the website database (KSVJClone). Safe to run again.
   sp_tb_member_fee_voucher_status returns, for the receipts of one member that have a voucher: the voucher, its type, IsPost and the
   number of ledger lines (Account_Transaction). The Member Ledger shows "Posted to ledger" when there are ledger lines.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.sp_tb_member_fee_voucher_status', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_tb_member_fee_voucher_status AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_tb_member_fee_voucher_status
(
     @MemberID  varchar(100)
    ,@CompanyID varchar(100) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT DISTINCT
           VoucherID   = f.VoucherID
         , VoucherType = v.VoucherType
         , IsPost      = ISNULL(v.IsPost, 0)
         , LedgerLines = (SELECT COUNT(*) FROM dbo.Account_Transaction t WHERE t.VoucherId = v.VoucherId)
    FROM dbo.tb_member_monthly_fee f
    JOIN dbo.Account_VoucherEMaster v ON CONVERT(varchar(30), v.VoucherId) = f.VoucherID
    WHERE f.memberID = @MemberID
      AND f.Credit > 0
      AND ISNULL(f.VoucherID, '') NOT IN ('', '0')
      AND (@CompanyID IS NULL OR @CompanyID = '' OR CONVERT(varchar(20), v.CompanyId) = @CompanyID);
END
GO

EXEC dbo.sp_tb_member_fee_voucher_status @MemberID = '31', @CompanyID = '1';
GO

SET NOEXEC OFF;
GO
