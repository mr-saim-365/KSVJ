/* ==========================================================================
   Dashboard: donation insights for the office (KPIs + charts)
   Run once on the website database (KSVJClone). Safe to run again.
   sp_dashboard_donations @CompanyID returns 5 result sets (locked receipts only, fiscal year = 1 July to 30 June):
     1 KPIs   : this fiscal year / last fiscal year / this month totals, receipts this fiscal year, members with fee dues and the dues amount
     2 nature : this fiscal year by nature of payment
     3 monthly: the last 12 months (monthly fee paid, other donations)
     4 donors : the 10 members who gave the most this fiscal year
     5 dues   : the 10 members with the highest unpaid monthly fee
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.sp_dashboard_donations', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_dashboard_donations AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_dashboard_donations
(
     @CompanyID varchar(100) = '1'
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today date = CONVERT(date, GETDATE());
    -- start of the fiscal year (1 July) that holds today, and of the one before
    DECLARE @FY date = CONVERT(date, DATEADD(MONTH, 6, DATEADD(YEAR, DATEDIFF(YEAR, 0, DATEADD(MONTH, -6, @Today)), 0)));
    DECLARE @PFY date = DATEADD(YEAR, -1, @FY);
    DECLARE @M0 date = CONVERT(date, DATEADD(MONTH, DATEDIFF(MONTH, 0, @Today), 0));
    DECLARE @M12 date = DATEADD(MONTH, -11, @M0);

    -- locked receipts of the company (a non-member donation has no member row: its company is the receipt's own company)
    SELECT f.memberFeeID, f.memberID, f.TransDate, Amount = CONVERT(decimal(18,2), f.Credit), f.SupportId, Nature = s.SupportName, IsFee = CASE WHEN f.SupportId = 21 THEN 1 ELSE 0 END
    INTO #R
    FROM dbo.tb_member_monthly_fee f
    LEFT JOIN dbo.tb_member_mst m ON m.memberId = f.memberID
    LEFT JOIN dbo.tb_member_support_mst s ON s.SupportType = f.TransType AND s.SupportId = f.SupportId
    WHERE f.Credit > 0 AND f.Locked = '1' AND f.TransType = 3
      AND (f.memberID IS NULL OR CONVERT(varchar(20), m.CompanyID) = @CompanyID);

    -- 1 KPIs
    SELECT ThisFY      = ISNULL((SELECT SUM(Amount) FROM #R WHERE TransDate >= @FY AND TransDate < DATEADD(YEAR, 1, @FY)), 0)
         , LastFY      = ISNULL((SELECT SUM(Amount) FROM #R WHERE TransDate >= @PFY AND TransDate < @FY), 0)
         , ThisMonth   = ISNULL((SELECT SUM(Amount) FROM #R WHERE TransDate >= @M0 AND TransDate < DATEADD(MONTH, 1, @M0)), 0)
         , ReceiptsFY  = (SELECT COUNT(*) FROM #R WHERE TransDate >= @FY AND TransDate < DATEADD(YEAR, 1, @FY))
         , DonorsFY    = (SELECT COUNT(DISTINCT memberID) FROM #R WHERE memberID IS NOT NULL AND TransDate >= @FY AND TransDate < DATEADD(YEAR, 1, @FY))
         , MembersWithDues = (SELECT COUNT(*) FROM (SELECT x.MemberID FROM dbo.tb_member_monthly_fee x JOIN dbo.tb_member_mst mm ON mm.memberId = x.MemberID
                                WHERE CONVERT(varchar(20), mm.CompanyID) = @CompanyID AND mm.Status = '0' AND mm.DughterOfJamat = '0' AND mm.Del = '0' AND x.SupportId = 21 AND x.TransType = 3
                                GROUP BY x.MemberID HAVING SUM(CONVERT(decimal(18,2), x.Debit)) - SUM(CONVERT(decimal(18,2), x.Credit)) > 0) d)
         , TotalDues   = ISNULL((SELECT SUM(b) FROM (SELECT b = SUM(CONVERT(decimal(18,2), x.Debit)) - SUM(CONVERT(decimal(18,2), x.Credit)) FROM dbo.tb_member_monthly_fee x JOIN dbo.tb_member_mst mm ON mm.memberId = x.MemberID
                                WHERE CONVERT(varchar(20), mm.CompanyID) = @CompanyID AND mm.Status = '0' AND mm.DughterOfJamat = '0' AND mm.Del = '0' AND x.SupportId = 21 AND x.TransType = 3
                                GROUP BY x.MemberID HAVING SUM(CONVERT(decimal(18,2), x.Debit)) - SUM(CONVERT(decimal(18,2), x.Credit)) > 0) d), 0);

    -- 2 this fiscal year by nature
    SELECT Nature = ISNULL(Nature, 'Other'), Total = SUM(Amount)
    FROM #R WHERE TransDate >= @FY AND TransDate < DATEADD(YEAR, 1, @FY)
    GROUP BY ISNULL(Nature, 'Other') ORDER BY SUM(Amount) DESC;

    -- 3 last 12 months
    SELECT MonthStart = mo.M
         , FeePaid    = ISNULL((SELECT SUM(Amount) FROM #R r WHERE r.IsFee = 1 AND r.TransDate >= mo.M AND r.TransDate < DATEADD(MONTH, 1, mo.M)), 0)
         , OtherPaid  = ISNULL((SELECT SUM(Amount) FROM #R r WHERE r.IsFee = 0 AND r.TransDate >= mo.M AND r.TransDate < DATEADD(MONTH, 1, mo.M)), 0)
    FROM (SELECT M = DATEADD(MONTH, n, @M12) FROM (VALUES (0),(1),(2),(3),(4),(5),(6),(7),(8),(9),(10),(11)) v(n)) mo
    ORDER BY mo.M;

    -- 4 top donors this fiscal year (members)
    SELECT TOP 10 m.memberId, m.MemberShipNo, m.MemberName, Total = SUM(r.Amount), Receipts = COUNT(*)
    FROM #R r JOIN dbo.tb_member_mst m ON m.memberId = r.memberID
    WHERE r.TransDate >= @FY AND r.TransDate < DATEADD(YEAR, 1, @FY)
    GROUP BY m.memberId, m.MemberShipNo, m.MemberName ORDER BY SUM(r.Amount) DESC;

    -- 5 highest unpaid monthly fee (active Member-type members)
    SELECT TOP 10 m.memberId, m.MemberShipNo, m.MemberName, Dues = SUM(CONVERT(decimal(18,2), x.Debit)) - SUM(CONVERT(decimal(18,2), x.Credit))
    FROM dbo.tb_member_monthly_fee x JOIN dbo.tb_member_mst m ON m.memberId = x.MemberID
    WHERE CONVERT(varchar(20), m.CompanyID) = @CompanyID AND m.Status = '0' AND m.DughterOfJamat = '0' AND m.Del = '0' AND x.SupportId = 21 AND x.TransType = 3
    GROUP BY m.memberId, m.MemberShipNo, m.MemberName
    HAVING SUM(CONVERT(decimal(18,2), x.Debit)) - SUM(CONVERT(decimal(18,2), x.Credit)) > 0
    ORDER BY SUM(CONVERT(decimal(18,2), x.Debit)) - SUM(CONVERT(decimal(18,2), x.Credit)) DESC;

    DROP TABLE #R;
END
GO

EXEC dbo.sp_dashboard_donations @CompanyID = '1';
GO

SET NOEXEC OFF;
GO
