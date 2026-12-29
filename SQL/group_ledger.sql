/* ==========================================================================
   Group Ledger (Accounts menu, after Accounts Ledger)
   Run once on the website database (KSVJClone). Safe to run again.
   sp_GroupLedger_groups lists the group (head) accounts to choose from, main accounts first.
   sp_GroupLedger_accounts lists the posting accounts (@GroupId empty = the whole chart) (IsHeadAccount = 'N') under a group account, at any depth,
   that have an opening balance in the fiscal year or any transaction. The page then builds the ledger of
   each one (AccountLedger) and shows them grouped, with a total per account and a grand total.
   Menu entry: given to the roles that have the Accounts Ledger menu.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.sp_GroupLedger_accounts', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_GroupLedger_accounts AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_GroupLedger_accounts
(
    @CompanyId     varchar(50),
    @GroupId       varchar(100),
    @FiscalYearId  varchar(50) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH Tree AS
    (
        SELECT a.AccountID, a.AccountTitle, a.IsHeadAccount, 0 AS Lvl
        FROM dbo.Account_Master1 a
        WHERE CONVERT(varchar(50), a.CompanyID) = @CompanyId
          AND (CONVERT(varchar(100), a.AccountID) = @GroupId OR (ISNULL(@GroupId, '') IN ('', '0') AND a.IsChildOf IS NULL))     -- no group = the whole chart (the main accounts)
        UNION ALL
        SELECT c.AccountID, c.AccountTitle, c.IsHeadAccount, t.Lvl + 1
        FROM dbo.Account_Master1 c
        JOIN Tree t ON CONVERT(varchar(100), c.IsChildOf) = CONVERT(varchar(100), t.AccountID)
        WHERE CONVERT(varchar(50), c.CompanyID) = @CompanyId AND t.Lvl < 10
    )
    SELECT AccountID = CONVERT(varchar(100), t.AccountID), t.AccountTitle
    FROM Tree t
    WHERE t.IsHeadAccount = 'N'
      AND ( EXISTS (SELECT 1 FROM dbo.Account_Transaction x
                    WHERE CONVERT(varchar(100), x.AccountIDNew) = CONVERT(varchar(100), t.AccountID)
                      AND CONVERT(varchar(50), x.CompanyID) = @CompanyId)
         OR EXISTS (SELECT 1 FROM dbo.FiscalYearOB o
                    WHERE CONVERT(varchar(100), o.AccountID) = CONVERT(varchar(100), t.AccountID)
                      AND CONVERT(varchar(50), o.CompanyID) = @CompanyId
                      AND (@FiscalYearId IS NULL OR @FiscalYearId = '' OR CONVERT(varchar(50), o.FiscalYearId) = @FiscalYearId)
                      AND (ISNULL(o.Debit, 0) <> 0 OR ISNULL(o.Credit, 0) <> 0)) )
    ORDER BY t.AccountID;
END
GO

/* ---- the group accounts to choose from: every head account, main accounts (level 1: Assets, Liabilities, Capital, Revenue, Expenses) first ---- */
IF OBJECT_ID('dbo.sp_GroupLedger_groups', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_GroupLedger_groups AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_GroupLedger_groups
(
    @CompanyId varchar(50)
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT AccountID = CONVERT(varchar(100), a.AccountID), a.AccountTitle, TotLevel = ISNULL(a.TotLevel, 1)
    FROM dbo.Account_Master1 a
    WHERE CONVERT(varchar(50), a.CompanyID) = @CompanyId AND a.IsHeadAccount = 'Y'
    ORDER BY a.AccountID;
END
GO

/* ---- menu entry (same roles as Accounts Ledger) ---- */
IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'AccountsLedger.aspx')
    RAISERROR('AccountsLedger.aspx not found in User_RoleAccessMaster - menu entry NOT added (run reports_ksvj.sql first).', 16, 1)
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT 'Group Ledger', 'GroupLedger.aspx', '', '', '', s.GroupName, ISNULL(s.Sort, 0) + 1, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = 'AccountsLedger.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = 'GroupLedger.aspx' AND x.CompanyID = s.CompanyID);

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
    JOIN dbo.User_RoleAccessMaster s ON s.ForMenu = ''AccountsLedger.aspx'' AND s.CompanyID = n.CompanyID
    JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = s.RoleAccessMasterId
    WHERE n.ForMenu = ''GroupLedger.aspx''
      AND d.RoleId <> 15
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql;
END
GO

-- check
SELECT m.ForMenu, m.MenuName, m.GroupName, m.CompanyID, COUNT(d.RoleId) AS Roles
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu IN ('GroupLedger.aspx', 'AccountsLedger.aspx')
GROUP BY m.ForMenu, m.MenuName, m.GroupName, m.CompanyID;
GO
EXEC dbo.sp_GroupLedger_accounts @CompanyId = '1', @GroupId = '1101', @FiscalYearId = NULL;
GO

SET NOEXEC OFF;
GO
