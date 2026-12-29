USE [KSVJClone];
GO
/* ==========================================================================
   99 - ROLLBACK of the accounts migration   (use only if you want to start again)

   !!  This DELETES ALL accounting rows of company 1 in KSVJClone:
       Account_Transaction, Account_VoucherEDetail, Account_VoucherEMaster, FiscalYearOB, Account_Master1, FiscalYear
       - including anything entered AFTER the migration. Back up the database first.
   !!  It also empties the cross reference tables (Account_IdMap, FiscalYear_IdMap) and the migration log.
   It does NOT touch the old database (KSVJ) and does not delete the voucher types.

   To run it, change @Confirm to 'YES'.
   ========================================================================== */
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Confirm varchar(3) = 'NO';      -- <<< change to YES to run

IF @Confirm <> 'YES'
BEGIN
    PRINT 'Nothing was deleted. Set @Confirm = ''YES'' to run the rollback.';
    RETURN;
END

BEGIN TRY
    BEGIN TRAN;

    DELETE FROM dbo.Account_Transaction   WHERE CompanyId = 1;
    DELETE FROM dbo.Account_VoucherEDetail WHERE CompanyId = 1;
    DELETE FROM dbo.Account_VoucherEMaster WHERE CompanyId = 1;
    DELETE FROM dbo.FiscalYearOB          WHERE CompanyID = 1;
    DELETE FROM dbo.Account_Master1       WHERE CompanyID = 1;
    DELETE FROM dbo.FiscalYear            WHERE CompanyID = '1';
    DELETE FROM dbo.Account_IdMap         WHERE NewCompanyID = 1;
    DELETE FROM dbo.FiscalYear_IdMap      WHERE NewCompanyID = 1;
    DELETE FROM dbo.Migration_Log         WHERE Step IN ('02_fiscal_year','03_chart_of_accounts','04_opening_balances','05_vouchers','06_transactions','07_indexes');

    COMMIT TRAN;
    PRINT 'Rollback done. Steps 02 to 07 can be run again (step 01 stays).';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRAN;
    DECLARE @Err nvarchar(2000) = ERROR_MESSAGE();
    THROW 50099, @Err, 1;
END CATCH
GO
