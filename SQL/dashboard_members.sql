/* ==========================================================================
   Dashboard: member insights for the office (KPIs + charts), by member type
   Run once on the website database (KSVJClone). Safe to run again.
   sp_dashboard_members @CompanyID returns 2 result sets (members not deleted; type = tb_member_mst.DughterOfJamat: 0 Member, 1 DOJ, 2 Overseas):
     1 types  : per type (Member, DOJ, Overseas) the active and the inactive members
     2 monthly: the last 12 months, members added (tb_member_mst.TransDate) per type
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.sp_dashboard_members', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_dashboard_members AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_dashboard_members
(
    @CompanyID varchar(50)
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @M12 date = DATEADD(MONTH, -11, DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1));

    -- 1 active / inactive per type
    SELECT t.TypeId, t.TypeName
         , Active   = (SELECT COUNT(*) FROM dbo.tb_member_mst m WHERE CONVERT(varchar(50), m.CompanyID) = @CompanyID AND m.Del = '0' AND m.Status = '0' AND m.DughterOfJamat = t.TypeId)
         , Inactive = (SELECT COUNT(*) FROM dbo.tb_member_mst m WHERE CONVERT(varchar(50), m.CompanyID) = @CompanyID AND m.Del = '0' AND m.Status <> '0' AND m.DughterOfJamat = t.TypeId)
    FROM (VALUES (0, 'Member'), (1, 'DOJ'), (2, 'Overseas')) t(TypeId, TypeName)
    ORDER BY t.TypeId;

    -- 2 members added per month and type, last 12 months
    SELECT MonthStart = mo.M
         , Members  = (SELECT COUNT(*) FROM dbo.tb_member_mst m WHERE CONVERT(varchar(50), m.CompanyID) = @CompanyID AND m.Del = '0' AND m.DughterOfJamat = 0 AND m.TransDate >= mo.M AND m.TransDate < DATEADD(MONTH, 1, mo.M))
         , Doj      = (SELECT COUNT(*) FROM dbo.tb_member_mst m WHERE CONVERT(varchar(50), m.CompanyID) = @CompanyID AND m.Del = '0' AND m.DughterOfJamat = 1 AND m.TransDate >= mo.M AND m.TransDate < DATEADD(MONTH, 1, mo.M))
         , Overseas = (SELECT COUNT(*) FROM dbo.tb_member_mst m WHERE CONVERT(varchar(50), m.CompanyID) = @CompanyID AND m.Del = '0' AND m.DughterOfJamat = 2 AND m.TransDate >= mo.M AND m.TransDate < DATEADD(MONTH, 1, mo.M))
    FROM (SELECT M = DATEADD(MONTH, n, @M12) FROM (VALUES (0),(1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11)) v(n)) mo
    ORDER BY mo.M;
END
GO

EXEC dbo.sp_dashboard_members @CompanyID = '1';
GO

SET NOEXEC OFF;
GO
