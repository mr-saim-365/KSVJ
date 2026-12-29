/* ==========================================================================
   Chart of Account page (Accounts menu) - view / search / Excel
   Run once on the website database (KSVJClone). Safe to run again.
   Adds dbo.Account_Master1_Coa_List and the menu entry Accounts -> Chart of Account
   (for the staff roles that have the Member List menu; the member role 15 does not get it).
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.Account_Master1_Coa_List', 'P') IS NULL
    EXEC('CREATE PROCEDURE dbo.Account_Master1_Coa_List AS RETURN 0');
GO

ALTER PROCEDURE dbo.Account_Master1_Coa_List
(
     @CompanyID    VARCHAR(100) = NULL
    ,@FiscalYearId VARCHAR(100) = NULL      -- opening balance of this year is shown (transaction accounts)
    ,@Search       VARCHAR(200) = NULL      -- part of the id, old id or title
    ,@Kind         CHAR(1)      = NULL      -- H = head accounts, T = transaction accounts, blank = all
    ,@Active       CHAR(1)      = NULL      -- Y / N, blank = all
)
AS
BEGIN
    SET NOCOUNT ON;
    SET @Search = NULLIF(LTRIM(RTRIM(@Search)), '');
    SET @Kind   = NULLIF(@Kind, '');
    SET @Active = NULLIF(@Active, '');
    DECLARE @FY int = CASE WHEN NULLIF(@FiscalYearId, '') IS NOT NULL AND @FiscalYearId NOT LIKE '%[^0-9]%' THEN CONVERT(int, @FiscalYearId) END;

    SELECT  a.AccountID
          , OldAccountID = ISNULL(a.AccountID1, '')
          , a.AccountTitle
          , AccountLevel = a.TotLevel
          , ParentID     = ISNULL(a.IsChildOf, '')
          , AccountKind  = CASE WHEN a.IsHeadAccount = 'Y' THEN 'Head' ELSE 'Transaction' END
          , AccountType  = CASE WHEN a.IsHeadAccount = 'Y' THEN 'GA' ELSE 'TA' END
          , Nature       = CASE a.nature WHEN 'A' THEN 'Asset' WHEN 'L' THEN 'Liability' WHEN 'E' THEN 'Expense'
                                         WHEN 'R' THEN 'Revenue' WHEN 'C' THEN 'Capital' ELSE ISNULL(a.nature, '') END
          , a.IsActive
          , Debit  = CASE WHEN a.IsHeadAccount = 'N' THEN ISNULL(ob.Debit, 0)  END
          , Credit = CASE WHEN a.IsHeadAccount = 'N' THEN ISNULL(ob.Credit, 0) END
    FROM dbo.Account_Master1 a
    OUTER APPLY (SELECT Debit = SUM(o.Debit), Credit = SUM(o.Credit)
                 FROM dbo.FiscalYearOB o
                 WHERE o.CompanyID = a.CompanyID AND o.AccountID = a.AccountID AND o.FiscalYearId = @FY) ob
    WHERE a.CompanyID = @CompanyID
      AND (@Kind IS NULL OR (@Kind = 'H' AND a.IsHeadAccount = 'Y') OR (@Kind = 'T' AND a.IsHeadAccount = 'N'))
      AND (@Active IS NULL OR a.IsActive = @Active)
      AND (@Search IS NULL OR a.AccountID LIKE '%' + @Search + '%' OR a.AccountID1 LIKE '%' + @Search + '%' OR a.AccountTitle LIKE '%' + @Search + '%')
    ORDER BY a.AccountID;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'MemberList.aspx')
    RAISERROR('MemberList.aspx not found in User_RoleAccessMaster - menu entry NOT added.', 16, 1)
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT 'Chart of Account', 'ChartOfAccount.aspx', '', '', '', s.GroupName, ISNULL(s.Sort, 0) + 7, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = 'MemberList.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = 'ChartOfAccount.aspx' AND x.CompanyID = s.CompanyID);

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
    WHERE n.ForMenu = ''ChartOfAccount.aspx''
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
WHERE m.ForMenu = 'ChartOfAccount.aspx'
GROUP BY m.ForMenu, m.MenuName, m.CompanyID;
GO

SET NOEXEC OFF;
GO
