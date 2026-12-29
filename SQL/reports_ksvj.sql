/* ==========================================================================
   KSVJ reports: Members Dues Detail, Accounts Ledger, Account Summary
   Run once on the website database (select it in the toolbar first). Safe to run again.
   1. dbo.rptAccountSummary   Account Summary (opening / debit / credit / balance per account) for a date range.
                              Same name and parameters as the old KSVJ procedure, but it reads the opening balance of the
                              fiscal year, writes nothing (no working tables) and uses the new account ids.
   2. menu entries            "Members Dues Detail", "Accounts Ledger", "Account Summary" for the staff roles that have
                              the Member List menu (the member role 15 does not get them).
   The ledger uses dbo.AccountLedger (fiscal-year aware since SQL/migration/13_report_procedures_fiscal_year.sql),
   the dues report uses the existing sp_tb_member_mst_sel / _rpt / _rpt1 / _rpt2.
   ========================================================================== */
/* safety: these procedures belong to the website database (KSVJClone), never to the old KSVJ database */
IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;      -- everything below is skipped (it is switched off again at the end)
END
GO
IF OBJECT_ID('dbo.rptAccountSummary') IS NULL
    EXEC ('CREATE PROCEDURE dbo.rptAccountSummary AS RETURN 0');
GO

ALTER PROCEDURE dbo.rptAccountSummary
(
     @Type               varchar(100) = NULL
    ,@CompanyID          varchar(100) = NULL
    ,@AccountID          varchar(100) = NULL      -- a group or ledger account id: everything under it (blank = all)
    ,@AccountIDNew       varchar(100) = NULL
    ,@DateFrom           datetime     = NULL
    ,@DateTo             datetime     = NULL
    ,@SessionID          varchar(100) = NULL
    ,@ActiveFiscalYearID varchar(100) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    IF @DateFrom IS NULL SET @DateFrom = '2000-01-01';
    IF @DateTo   IS NULL SET @DateTo   = CAST(GETDATE() AS date);

    SET @DateFrom = CAST(CAST(@DateFrom AS date) AS datetime);
    SET @DateTo   = DATEADD(MILLISECOND, -3, DATEADD(DAY, 1, CAST(CAST(@DateTo AS date) AS datetime)));

    -- the fiscal year of the report: the one given, else the one that holds @DateFrom
    DECLARE @FYId int = CASE WHEN LTRIM(RTRIM(ISNULL(@ActiveFiscalYearID, ''))) NOT LIKE '%[^0-9]%' AND LTRIM(RTRIM(ISNULL(@ActiveFiscalYearID, ''))) <> '' THEN CONVERT(int, LTRIM(RTRIM(@ActiveFiscalYearID))) END, @FYFrom datetime;

    IF @FYId IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.FiscalYear f WHERE f.FiscalYearId = @FYId AND f.CompanyID = @CompanyID)
    BEGIN
        SET @FYId = NULL;
        SELECT TOP 1 @FYId = f.FiscalYearId FROM dbo.FiscalYear f
        WHERE f.CompanyID = @CompanyID AND @DateFrom >= f.StartDate AND @DateFrom < DATEADD(DAY, 1, f.EndDate)
        ORDER BY f.StartDate DESC;
    END

    SELECT @FYFrom = StartDate FROM dbo.FiscalYear WHERE FiscalYearId = @FYId AND CompanyID = @CompanyID;

    DECLARE @Acc varchar(100) = NULLIF(NULLIF(LTRIM(RTRIM(ISNULL(@AccountID, ''))), ''), '0');

    ;WITH ob AS
    (
        SELECT AccountID, SUM(ISNULL(Debit, 0)) AS D, SUM(ISNULL(Credit, 0)) AS C
        FROM dbo.FiscalYearOB
        WHERE CompanyID = @CompanyID AND FiscalYearId = @FYId
        GROUP BY AccountID
    ),
    tx AS
    (
        SELECT t.AccountIDNew AS AccountID,
               SUM(CASE WHEN t.TransactionDate <  @DateFrom AND (@FYFrom IS NULL OR t.TransactionDate >= @FYFrom) THEN ISNULL(t.Debit, 0)  ELSE 0 END) AS BeforeD,
               SUM(CASE WHEN t.TransactionDate <  @DateFrom AND (@FYFrom IS NULL OR t.TransactionDate >= @FYFrom) THEN ISNULL(t.Credit, 0) ELSE 0 END) AS BeforeC,
               SUM(CASE WHEN t.TransactionDate >= @DateFrom AND t.TransactionDate <= @DateTo THEN ISNULL(t.Debit, 0)  ELSE 0 END) AS D,
               SUM(CASE WHEN t.TransactionDate >= @DateFrom AND t.TransactionDate <= @DateTo THEN ISNULL(t.Credit, 0) ELSE 0 END) AS C
        FROM dbo.Account_Transaction t
        WHERE t.CompanyId = @CompanyID AND t.AccountIDNew IS NOT NULL AND t.TransactionDate <= @DateTo
        GROUP BY t.AccountIDNew
    ),
    x AS
    (
        SELECT a.IsChildOf, a.AccountID, a.AccountTitle, a.IsHeadAccount, a.TotLevel, a.Level1,
               ExpHeadName = ISNULL(CONVERT(varchar(100), a.Level1), '') + '-' + ISNULL(main.AccountTitle, '')
                           + '-' + ISNULL(CONVERT(varchar(100), a.IsChildOf), '') + '-' + ISNULL(grp.AccountTitle, ''),
               -- the opening is rounded to whole rupees, exactly like the old rptAccountSummary of KSVJ (paisa in the opening balances do not show)
               Opening = CAST(ROUND(ISNULL(ob.D, 0) - ISNULL(ob.C, 0) + ISNULL(tx.BeforeD, 0) - ISNULL(tx.BeforeC, 0), 0) AS numeric(18, 2)),
               Debit   = CAST(ISNULL(tx.D, 0) AS numeric(18, 2)),
               Credit  = CAST(ISNULL(tx.C, 0) AS numeric(18, 2))
        FROM dbo.Account_Master1 a
        LEFT JOIN ob ON ob.AccountID = a.AccountID
        LEFT JOIN tx ON tx.AccountID = a.AccountID
        LEFT JOIN dbo.Account_Master1 main ON main.CompanyID = a.CompanyID AND main.AccountID = LEFT(a.AccountID, 1) AND main.IsChildOf IS NULL
        LEFT JOIN dbo.Account_Master1 grp  ON grp.CompanyID = a.CompanyID AND grp.IsHeadAccount = 'Y' AND grp.AccountID = a.IsChildOf
        WHERE a.CompanyID = @CompanyID
          AND a.IsHeadAccount = 'N'
          AND (@Acc IS NULL OR a.AccountID LIKE @Acc + '%')
    )
    SELECT ID = ROW_NUMBER() OVER (ORDER BY x.Level1, x.IsChildOf, x.AccountID),
           x.IsChildOf, x.AccountID, x.ExpHeadName, x.AccountTitle, x.IsHeadAccount, x.TotLevel,
           x.Opening, x.Debit, x.Credit,
           Balance = x.Opening + x.Debit - x.Credit
    FROM x
    WHERE x.Opening <> 0 OR x.Debit <> 0 OR x.Credit <> 0
    ORDER BY x.Level1, x.IsChildOf, x.AccountID;
END
GO

/* ---- menu entries (staff roles = the roles of Member List except the member role 15) ---- */
IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'MemberList.aspx')
    RAISERROR('MemberList.aspx not found in User_RoleAccessMaster - menu entries NOT added.', 16, 1)
ELSE
BEGIN
    DECLARE @pages TABLE (Title varchar(100), Page varchar(100), Ord int);
    INSERT @pages VALUES ('Members Dues Detail', 'MemberDuesDetail.aspx', 3), ('Accounts Ledger', 'AccountsLedger.aspx', 4), ('Account Summary', 'AccountSummary.aspx', 5);

    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT p.Title, p.Page, '', '', '', s.GroupName, ISNULL(s.Sort, 0) + p.Ord, s.CompanyID
    FROM dbo.User_RoleAccessMaster s CROSS JOIN @pages p
    WHERE s.ForMenu = 'MemberList.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = p.Page AND x.CompanyID = s.CompanyID);

    -- copy every column of the Member List role rows (the detail table has more columns on some databases)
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
    JOIN dbo.User_RoleAccessMaster s ON s.ForMenu = ''MemberList.aspx'' AND s.CompanyID = n.CompanyID
    JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = s.RoleAccessMasterId
    WHERE n.ForMenu IN (''MemberDuesDetail.aspx'', ''AccountsLedger.aspx'', ''AccountSummary.aspx'')
      AND d.RoleId <> 15
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql;
END
GO

-- check
SELECT m.ForMenu, m.MenuName, m.CompanyID, COUNT(d.RoleId) AS Roles
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu IN ('MemberDuesDetail.aspx', 'AccountsLedger.aspx', 'AccountSummary.aspx')
GROUP BY m.ForMenu, m.MenuName, m.CompanyID ORDER BY m.ForMenu;
GO

SET NOEXEC OFF;
GO
