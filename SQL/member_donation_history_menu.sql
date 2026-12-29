/* ==========================================================================
   Member Donation History (Member menu, after Member List) - menu entry
   Run once on the website database (KSVJClone). Safe to run again.
   The page picks any member and opens that member's donation history (MemberFeeReceipt.aspx).
   Given to the staff roles that have the Member List menu (not the member role 15).
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'MemberList.aspx')
    RAISERROR('MemberList.aspx not found in User_RoleAccessMaster - menu entry NOT added.', 16, 1)
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT 'Member Donation History', 'MemberDonationHistory.aspx', '', '', '', s.GroupName, ISNULL(s.Sort, 0) + 1, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = 'MemberList.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = 'MemberDonationHistory.aspx' AND x.CompanyID = s.CompanyID);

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
    WHERE n.ForMenu = ''MemberDonationHistory.aspx''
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
WHERE m.ForMenu IN ('MemberDonationHistory.aspx', 'MemberList.aspx')
GROUP BY m.ForMenu, m.MenuName, m.GroupName, m.CompanyID;
GO

SET NOEXEC OFF;
GO
