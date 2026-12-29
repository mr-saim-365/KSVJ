/* ==========================================================================
   Report: Daily Vouchers - Nature Wise (Reports -> Accounts)
   Run once on the website database (KSVJClone). Safe to run again.
   Adds dbo.Account_Daily_Vouchers_Nature and the report menu entry (same roles as Account Summary).
   One row per voucher line: voucher date, nature of the line's account (Asset / Liability / Capital / Revenue / Expense),
   voucher, account, narration, debit, credit. For a Payment / Receipt voucher the lines are the accounts paid / received;
   the cash or bank account of the voucher is not a line.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.Account_Daily_Vouchers_Nature', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.Account_Daily_Vouchers_Nature AS RETURN 0');
GO

ALTER PROCEDURE dbo.Account_Daily_Vouchers_Nature
(
     @CompanyID  varchar(100) = NULL
    ,@DateFrom   datetime     = NULL
    ,@DateTo     datetime     = NULL
    ,@Nature     char(1)      = NULL      -- A / L / C / R / E, blank = all
    ,@PostedOnly bit          = 1         -- 1 = posted vouchers only, 0 = posted and not posted
)
AS
BEGIN
    SET NOCOUNT ON;

    SET @Nature   = NULLIF(LTRIM(RTRIM(@Nature)), '');
    SET @DateFrom = CONVERT(date, ISNULL(@DateFrom, '19000101'));
    SET @DateTo   = DATEADD(DAY, 1, CONVERT(date, ISNULL(@DateTo, '20991231')));

    SELECT  m.VoucherDate
           ,NatureCode  = ISNULL(a.nature, '')
           ,Nature      = CASE a.nature WHEN 'A' THEN 'Asset' WHEN 'L' THEN 'Liability' WHEN 'C' THEN 'Capital'
                                        WHEN 'R' THEN 'Revenue' WHEN 'E' THEN 'Expense' ELSE 'Other' END
           ,GroupName   = CONVERT(varchar(11), m.VoucherDate, 106) + '  -  '
                        + CASE a.nature WHEN 'A' THEN 'Asset' WHEN 'L' THEN 'Liability' WHEN 'C' THEN 'Capital'
                                        WHEN 'R' THEN 'Revenue' WHEN 'E' THEN 'Expense' ELSE 'Other' END
           ,m.VoucherId
           ,m.VoucherType
           ,AccountID    = d.AccountIDNew
           ,AccountTitle = a.AccountTitle
           ,Narration    = ISNULL(d.Narration, ISNULL(m.Narration, ''))
           ,Debit        = CONVERT(decimal(18, 2), ISNULL(d.Debit, 0))
           ,Credit       = CONVERT(decimal(18, 2), ISNULL(d.Credit, 0))
           ,IsPost       = CONVERT(bit, ISNULL(m.IsPost, 0))
    FROM    dbo.Account_VoucherEMaster m
    JOIN    dbo.Account_VoucherEDetail d ON d.VoucherId = m.VoucherId
    LEFT JOIN dbo.Account_Master1 a ON a.CompanyID = m.CompanyId AND a.AccountID = d.AccountIDNew
    WHERE   m.CompanyId = TRY_CONVERT(int, @CompanyID)
      AND   m.VoucherDate >= @DateFrom AND m.VoucherDate < @DateTo
      AND   (@PostedOnly = 0 OR ISNULL(m.IsPost, 0) = 1)
      AND   (@Nature IS NULL OR a.nature = @Nature)
    ORDER BY m.VoucherDate, CASE a.nature WHEN 'A' THEN 1 WHEN 'L' THEN 2 WHEN 'C' THEN 3 WHEN 'R' THEN 4 WHEN 'E' THEN 5 ELSE 6 END,
             m.VoucherId, d.VoucherDetailId;
END
GO

/* ----- menu entry: Reports -> Accounts, same roles as Account Summary ----- */
IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'AccountSummary.aspx')
    RAISERROR('AccountSummary.aspx not found in User_RoleAccessMaster - menu entry NOT added.', 16, 1)
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT 'Daily Vouchers - Nature Wise', 'DailyVouchersNature.aspx', '', '', '', s.GroupName, ISNULL(s.Sort, 0) + 1, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = 'AccountSummary.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = 'DailyVouchersNature.aspx' AND x.CompanyID = s.CompanyID);

    DECLARE @cols nvarchar(max), @sel nvarchar(max);

    SELECT @cols = STUFF((SELECT ', ' + QUOTENAME(c.name) FROM sys.columns c
                          WHERE c.object_id = OBJECT_ID('dbo.User_RoleAccessDetail') AND c.is_identity = 0 AND c.is_computed = 0
                            AND c.name <> 'RoleAccessMasterId' ORDER BY c.column_id FOR XML PATH('')), 1, 2, ''),
           @sel  = STUFF((SELECT ', d.' + QUOTENAME(c.name) FROM sys.columns c
                          WHERE c.object_id = OBJECT_ID('dbo.User_RoleAccessDetail') AND c.is_identity = 0 AND c.is_computed = 0
                            AND c.name <> 'RoleAccessMasterId' ORDER BY c.column_id FOR XML PATH('')), 1, 2, '');

    DECLARE @sql nvarchar(max) = N'
    INSERT INTO dbo.User_RoleAccessDetail (RoleAccessMasterId, ' + @cols + N')
    SELECT n.RoleAccessMasterId, ' + @sel + N'
    FROM dbo.User_RoleAccessMaster n
    JOIN dbo.User_RoleAccessMaster s ON s.ForMenu = ''AccountSummary.aspx'' AND s.CompanyID = n.CompanyID
    JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = s.RoleAccessMasterId
    WHERE n.ForMenu = ''DailyVouchersNature.aspx''
      AND d.RoleId <> 15
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql;
END
GO

SET NOEXEC OFF;
GO
