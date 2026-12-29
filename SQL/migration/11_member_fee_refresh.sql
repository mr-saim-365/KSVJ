USE [KSVJClone];
GO
/* ==========================================================================
   STEP 11 - refresh the member fee table from the old KSVJ database (same ids, updated data)
   Source database name: [KSVJ]   (replace if the server uses another name)

   dbo.tb_member_monthly_fee of KSVJClone is emptied (TRUNCATE) and filled again from KSVJ.dbo.tb_member_monthly_fee
   with the SAME memberFeeID numbers (identity insert), so every row keeps its id, and the rows that changed or were added
   in the old database since the first copy come with it.

   It is safe by design:
     - PREVIEW first: with @Confirm = 'NO' (the default) nothing is changed, it only shows the comparison.
     - It stops if KSVJClone has a fee row that the old database does not have (that row would be lost).
     - A backup copy of the table is made first:  dbo.tb_member_monthly_fee_bak_YYYYMMDD  (drop it when satisfied).
     - Everything runs in one transaction; counts, total debit, total credit and the highest id are checked against the
       old table, any difference rolls everything back.
     - Only the 19 original columns are copied. The column PreviousAccountID (added by step 10) stays empty.

   WHEN: run it before the accounts migration (steps 01 to 08). Run step 10 AFTER it (and after step 03): step 10 turns the
   account ids of the fee rows (1306001 ...) into the new ids. If step 10 was already run, run it again after this refresh.
   Take a backup of KSVJClone first.
   ========================================================================== */
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Confirm varchar(3) = 'NO';      -- change to 'YES' to do the refresh

IF OBJECT_ID('KSVJ.dbo.tb_member_monthly_fee') IS NULL
BEGIN RAISERROR('KSVJ.dbo.tb_member_monthly_fee was not found. Check the old database name.', 16, 1); RETURN; END

/* ---------- comparison ---------- */
DECLARE @oldRows int, @newRows int, @onlyOld int, @onlyNew int, @changed int, @same int;
DECLARE @oldDebit decimal(18,2), @newDebit decimal(18,2), @oldCredit decimal(18,2), @newCredit decimal(18,2), @oldMax int, @newMax int;

SELECT @oldRows = COUNT(*), @oldDebit = ISNULL(SUM(Debit), 0), @oldCredit = ISNULL(SUM(Credit), 0), @oldMax = ISNULL(MAX(memberFeeID), 0)
FROM KSVJ.dbo.tb_member_monthly_fee;
SELECT @newRows = COUNT(*), @newDebit = ISNULL(SUM(Debit), 0), @newCredit = ISNULL(SUM(Credit), 0), @newMax = ISNULL(MAX(memberFeeID), 0)
FROM dbo.tb_member_monthly_fee;

SELECT @onlyOld = COUNT(*) FROM KSVJ.dbo.tb_member_monthly_fee o
WHERE NOT EXISTS (SELECT 1 FROM dbo.tb_member_monthly_fee n WHERE n.memberFeeID = o.memberFeeID);
SELECT @onlyNew = COUNT(*) FROM dbo.tb_member_monthly_fee n
WHERE NOT EXISTS (SELECT 1 FROM KSVJ.dbo.tb_member_monthly_fee o WHERE o.memberFeeID = n.memberFeeID);

SELECT @same = COUNT(*), @changed = SUM(CASE WHEN
       ISNULL(o.memberID, -1) <> ISNULL(n.memberID, -1) OR ISNULL(o.MonthID, -1) <> ISNULL(n.MonthID, -1)
    OR ISNULL(o.Credit, 0) <> ISNULL(n.Credit, 0) OR ISNULL(o.Debit, 0) <> ISNULL(n.Debit, 0)
    OR ISNULL(o.TransType, -1) <> ISNULL(n.TransType, -1) OR ISNULL(o.VoucherID, -1) <> ISNULL(n.VoucherID, -1)
    OR ISNULL(o.AccountID, '') <> ISNULL(n.AccountID, '') OR ISNULL(o.Locked, 0) <> ISNULL(n.Locked, 0)
    OR ISNULL(o.PaymentMode, -1) <> ISNULL(n.PaymentMode, -1) OR ISNULL(o.Narration, '') <> ISNULL(n.Narration, '')
    OR ISNULL(CONVERT(varchar(30), o.TransDate, 121), '') <> ISNULL(CONVERT(varchar(30), n.TransDate, 121), '')
    THEN 1 ELSE 0 END)
FROM KSVJ.dbo.tb_member_monthly_fee o
JOIN dbo.tb_member_monthly_fee n ON n.memberFeeID = o.memberFeeID;

SELECT Item, Old_KSVJ, KSVJClone_now FROM
(
    SELECT 1 AS Ord, 'Rows' AS Item, CAST(@oldRows AS varchar(30)) AS Old_KSVJ, CAST(@newRows AS varchar(30)) AS KSVJClone_now
    UNION ALL SELECT 2, 'Highest memberFeeID', CAST(@oldMax AS varchar(30)), CAST(@newMax AS varchar(30))
    UNION ALL SELECT 3, 'Total debit', CAST(@oldDebit AS varchar(30)), CAST(@newDebit AS varchar(30))
    UNION ALL SELECT 4, 'Total credit', CAST(@oldCredit AS varchar(30)), CAST(@newCredit AS varchar(30))
    UNION ALL SELECT 5, 'Rows only in the old database (will be added)', CAST(@onlyOld AS varchar(30)), ''
    UNION ALL SELECT 6, 'Rows only in KSVJClone (must be 0, otherwise the refresh stops)', '', CAST(@onlyNew AS varchar(30))
    UNION ALL SELECT 7, 'Same id, data changed (will be updated)', CAST(ISNULL(@changed, 0) AS varchar(30)), ''
    UNION ALL SELECT 8, 'Same id, identical', CAST(ISNULL(@same, 0) - ISNULL(@changed, 0) AS varchar(30)), ''
) x ORDER BY Ord;

IF @onlyNew > 0
BEGIN
    SELECT TOP 50 n.* FROM dbo.tb_member_monthly_fee n
    WHERE NOT EXISTS (SELECT 1 FROM KSVJ.dbo.tb_member_monthly_fee o WHERE o.memberFeeID = n.memberFeeID);
    RAISERROR('KSVJClone has fee rows that the old database does not have (listed above). They would be lost. Nothing changed.', 16, 1);
    RETURN;
END

IF @Confirm <> 'YES'
BEGIN
    PRINT 'PREVIEW only - nothing was changed. Set @Confirm = ''YES'' at the top and run again to refresh the table.';
    RETURN;
END

/* ---------- refresh ---------- */
DECLARE @bak sysname = N'tb_member_monthly_fee_bak_' + CONVERT(char(8), GETDATE(), 112);
DECLARE @sql nvarchar(max) = N'SELECT * INTO dbo.' + QUOTENAME(@bak) + N' FROM dbo.tb_member_monthly_fee';

IF OBJECT_ID(N'dbo.' + @bak) IS NULL
    EXEC sys.sp_executesql @sql;

BEGIN TRY
    BEGIN TRAN;

    TRUNCATE TABLE dbo.tb_member_monthly_fee;

    SET IDENTITY_INSERT dbo.tb_member_monthly_fee ON;

    INSERT INTO dbo.tb_member_monthly_fee
        (memberFeeID, AccountID, SupportID, TransType, memberID, FeeSlabID, MonthID, TransDate, ChequeDate, ChequeNo,
         Credit, Debit, Narration, PostDate, VoucherID, PaymentMode, Locked, Name, Country)
    SELECT
         o.memberFeeID, o.AccountID, o.SupportID, o.TransType, o.memberID, o.FeeSlabID, o.MonthID, o.TransDate, o.ChequeDate, o.ChequeNo,
         o.Credit, o.Debit, o.Narration, o.PostDate, o.VoucherID, o.PaymentMode, o.Locked, o.Name, o.Country
    FROM KSVJ.dbo.tb_member_monthly_fee o
    ORDER BY o.memberFeeID;

    SET IDENTITY_INSERT dbo.tb_member_monthly_fee OFF;

    DECLARE @rows int, @deb decimal(18,2), @cred decimal(18,2), @mx int;
    SELECT @rows = COUNT(*), @deb = ISNULL(SUM(Debit), 0), @cred = ISNULL(SUM(Credit), 0), @mx = ISNULL(MAX(memberFeeID), 0)
    FROM dbo.tb_member_monthly_fee;

    IF @rows <> @oldRows OR @deb <> @oldDebit OR @cred <> @oldCredit OR @mx <> @oldMax
        RAISERROR('The copied totals do not match the old table. Rolled back.', 16, 1);

    COMMIT TRAN;
    PRINT CONCAT('Member fee refreshed: ', @rows, ' rows, same ids. Backup of the previous content: dbo.', @bak);
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRAN;
    DECLARE @Err nvarchar(2000) = ERROR_MESSAGE();
    THROW 50011, @Err, 1;
END CATCH
GO

-- check
SELECT COUNT(*) AS Rows, MIN(memberFeeID) AS FirstId, MAX(memberFeeID) AS LastId, SUM(Debit) AS TotalDebit, SUM(Credit) AS TotalCredit
FROM dbo.tb_member_monthly_fee;
GO
