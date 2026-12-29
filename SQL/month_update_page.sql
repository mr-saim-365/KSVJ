/* ==========================================================================
   Month Update page (Setup -> Member -> Month Update)
   Run once on the website database (KSVJClone). Safe to run again. Needs SQL\monthly_fee_catchup.sql (sp_Month_Detail_ensure,
   sp_tb_member_fee_gen_auto, tb_member_fee_gen_log) to have been run before.
   Adds dbo.Month_Detail_List (the months with the number of members charged in each) and the menu entry,
   given to the roles that have the Member Monthly Fee Slab page.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.Month_Detail_List', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.Month_Detail_List AS RETURN 0');
GO
ALTER PROCEDURE dbo.Month_Detail_List
(
     @CompanyID VARCHAR(100) = '1'
    ,@Months    INT          = 36            -- newest N months (0 = all months that have dates)
)
AS
BEGIN
    SET NOCOUNT ON;
    IF @Months IS NULL OR @Months < 0 SET @Months = 36;

    SELECT  d.MonthID
          , d.[Year]
          , d.MonthName
          , d.StartingDate
          , d.EndingDate
          , MembersCharged = ISNULL(c.Members, 0)
          , TotalCharged   = ISNULL(c.Amount, 0)
          , FeeStatus      = CASE WHEN d.StartingDate > CONVERT(date, GETDATE()) THEN 'Not started'
                                  WHEN ISNULL(c.Members, 0) = 0 THEN 'Not generated'
                                  ELSE 'Generated' END
    FROM (SELECT TOP (CASE WHEN @Months = 0 THEN 100000 ELSE @Months END) *
          FROM dbo.Month_Detail
          WHERE StartingDate IS NOT NULL
          ORDER BY StartingDate DESC) d
    OUTER APPLY (SELECT Members = COUNT(DISTINCT f.MemberID),
                        Amount  = SUM(CONVERT(decimal(18, 2), f.Debit))
                 FROM dbo.tb_member_monthly_fee f
                 JOIN dbo.tb_member_mst m ON m.memberId = f.MemberID
                 WHERE CONVERT(varchar(20), m.CompanyID) = @CompanyID
                   AND f.TransType = '3' AND f.SupportId = '21' AND f.Debit > 0
                   AND f.TransDate >= d.StartingDate AND f.TransDate <= d.EndingDate) c
    ORDER BY d.StartingDate DESC;
END
GO

/* ---------------------------------------------------------------- menu entry: Setup -> Member -> Month Update */
IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'MemberMonthlyFeeSlab.aspx')
    RAISERROR('MemberMonthlyFeeSlab.aspx not found in User_RoleAccessMaster - menu entry NOT added.', 16, 1)
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT 'Month Update', 'MemberMonthDetail.aspx', s.ForNew, s.ForUpdate, s.ForDelete, s.GroupName, ISNULL(s.Sort, 0) + 1, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = 'MemberMonthlyFeeSlab.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = 'MemberMonthDetail.aspx' AND x.CompanyID = s.CompanyID);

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
    JOIN dbo.User_RoleAccessMaster s ON s.ForMenu = ''MemberMonthlyFeeSlab.aspx'' AND s.CompanyID = n.CompanyID
    JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = s.RoleAccessMasterId
    WHERE n.ForMenu = ''MemberMonthDetail.aspx''
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql;
END
GO

-- check
EXEC dbo.Month_Detail_List @CompanyID = '1', @Months = 6;

SELECT m.ForMenu, m.MenuName, m.GroupName, m.CompanyID, COUNT(d.RoleId) AS Roles
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu IN ('MemberMonthDetail.aspx', 'MemberMonthlyFeeSlab.aspx')
GROUP BY m.ForMenu, m.MenuName, m.GroupName, m.CompanyID;
GO

SET NOEXEC OFF;
GO
