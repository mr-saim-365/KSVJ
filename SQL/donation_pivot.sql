/* ==========================================================================
   Donation Pivot (Accounts menu): donations received by nature of payment (rows) and month (columns)
   Run once on the website database (KSVJClone). Safe to run again.
   sp_Donation_Pivot returns the received amount per nature and month for a period: only locked receipts
   (tb_member_monthly_fee, TransType 3, credit side). The page turns it into the pivot (months in columns).
   Optional member: @MemberID, or @MemberShipNo (full, or the number after the dash) = the pivot of one member (a second result set
   then holds that member). Result sets: 1 donations per nature and month, 2 the member (empty when no member was asked for).
   Menu entry: given to the roles that have Members Ledger.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.sp_Donation_Pivot', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Donation_Pivot AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Donation_Pivot
(
    @CompanyID    varchar(50),
    @DateFrom     datetime,
    @DateTo       datetime,
    @MemberID     varchar(50) = NULL,
    @MemberShipNo varchar(100) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    SET @MemberID = LTRIM(RTRIM(ISNULL(@MemberID, '')));
    SET @MemberShipNo = LTRIM(RTRIM(ISNULL(@MemberShipNo, '')));

    DECLARE @from datetime = CONVERT(datetime, CONVERT(date, @DateFrom));
    DECLARE @to   datetime = DATEADD(DAY, 1, CONVERT(datetime, CONVERT(date, @DateTo)));     -- up to the end of the last day
    DECLARE @mid int = NULL, @cnt int;

    -- one member: by id, or by membership no (full, or the number after the dash); it must be exactly one member
    IF (@MemberID <> '' AND @MemberID <> '0') OR @MemberShipNo <> ''
    BEGIN
        SELECT @cnt = COUNT(*), @mid = MIN(m.memberId)
        FROM dbo.tb_member_mst m
        WHERE CONVERT(varchar(50), m.CompanyID) = @CompanyID AND ISNULL(m.Del, 0) = 0
          AND ( (@MemberID <> '' AND @MemberID <> '0' AND CONVERT(varchar(50), m.memberId) = @MemberID)
             OR (@MemberID IN ('', '0') AND @MemberShipNo <> '' AND (m.MemberShipNo = @MemberShipNo OR m.MemberShipNo LIKE '%-' + @MemberShipNo)) );

        IF @cnt = 0
            THROW 50021, 'No member found with this membership no.', 1;

        IF @cnt > 1
            THROW 50022, 'More than one member matches this number: type the full membership no.', 1;
    END

    -- 1 the donations received per nature and month
    SELECT f.SupportID
         , Nature = ISNULL(NULLIF(LTRIM(RTRIM(s.SupportName)), ''), 'Support ' + CONVERT(varchar(20), f.SupportID))
         , IsFee = CASE WHEN f.SupportID = 21 THEN 1 ELSE 0 END               -- 21 = the monthly fee ("Monthly Donation")
         , MonthStart = DATEFROMPARTS(YEAR(f.TransDate), MONTH(f.TransDate), 1)
         , Amount = SUM(CONVERT(numeric(18, 2), f.Credit))
         , Receipts = COUNT(*)
    FROM dbo.tb_member_monthly_fee f
    JOIN dbo.tb_member_mst m ON m.memberId = f.memberID
    LEFT JOIN dbo.tb_member_support_mst s ON s.SupportType = f.TransType AND s.SupportId = f.SupportID
    WHERE CONVERT(varchar(50), m.CompanyID) = @CompanyID
      AND f.TransType = 3 AND f.Locked = 1 AND f.Credit > 0
      AND f.TransDate >= @from AND f.TransDate < @to
      AND (@mid IS NULL OR f.memberID = @mid)
    GROUP BY f.SupportID, s.SupportName, DATEFROMPARTS(YEAR(f.TransDate), MONTH(f.TransDate), 1)
    ORDER BY CASE WHEN f.SupportID = 21 THEN 0 ELSE 1 END, Nature, MonthStart;

    -- 2 the member (only when one member was asked for)
    SELECT m.memberId, m.MemberShipNo, m.MemberName, m.MemberFatherName
    FROM dbo.tb_member_mst m
    WHERE m.memberId = @mid;
END
GO

/* ---- menu entry (same roles as Members Ledger) ---- */
IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'MembersLedger.aspx')
    RAISERROR('MembersLedger.aspx not found in User_RoleAccessMaster - menu entry NOT added.', 16, 1)
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT 'Donation Pivot', 'DonationPivot.aspx', '', '', '', s.GroupName, ISNULL(s.Sort, 0) + 1, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = 'MembersLedger.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = 'DonationPivot.aspx' AND x.CompanyID = s.CompanyID);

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
    JOIN dbo.User_RoleAccessMaster s ON s.ForMenu = ''MembersLedger.aspx'' AND s.CompanyID = n.CompanyID
    JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = s.RoleAccessMasterId
    WHERE n.ForMenu = ''DonationPivot.aspx''
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql;
END
GO

-- check
SELECT m.ForMenu, m.MenuName, m.GroupName, m.CompanyID, COUNT(d.RoleId) AS Roles
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu IN ('MembersLedger.aspx', 'DonationPivot.aspx')
GROUP BY m.ForMenu, m.MenuName, m.GroupName, m.CompanyID;
GO
EXEC dbo.sp_Donation_Pivot @CompanyID = '1', @DateFrom = '2026-07-01', @DateTo = '2027-06-30';
GO

SET NOEXEC OFF;
GO
