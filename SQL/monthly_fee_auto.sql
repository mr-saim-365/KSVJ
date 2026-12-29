/* ==========================================================================
   KSVJ - monthly member fee: Member type only + automatic generation on the 1st

   Run in SSMS on the website's database (ksvjClone) after a BACKUP.
   Run the whole file; the GO lines split it into steps.

   Member type (tb_member_mst.DughterOfJamat):  0 = Member   1 = DOJ   2 = Overseas
   Only type 0 (Member) is charged.

   1. sp_tb_member_fee_gen             monthly charge: Member only (was already), this company only,
                                       and never a second charge for a member / month
   2. sp_tb_member_fee_gen_of_new      arrears of a son who turned 18: Member only
      sp_tb_member_fee_gen_of_new_member   (same rule)
   3. sp_tb_member_fee_gen_auto        picks today's month and runs (1); stops with a clear error
                                       when the month or its fee slab is missing
   4. SQL Agent job                    runs (3) every day at 01:00 (charges on the 1st, catches up
                                       if a day was missed, never charges twice)

   Month_Detail currently runs to 2027-06-30: add the later months before then, otherwise the job stops
   with a message saying the month is missing.

   BEFORE the job can work there must be a fee slab that covers the current month.
   The newest slab ends 2025-12-31. See step 0 below.
   ========================================================================== */


/* ---- 0. Fee slab for 2026 onward (NOT run: set the real amount first) ----
   The monthly charge joins Month_Detail to tb_member_monthly_fee_slab. With no slab for a month it
   inserts nothing. Un-comment, set the amount, run once:

   INSERT INTO dbo.tb_member_monthly_fee_slab (CompanyID, SupportID, Amount, LateCharges, SDate, EDate)
   VALUES (1, 21, <MONTHLY AMOUNT>, 0, '2026-01-01', '2099-12-31');
*/


/* ---- 1. Monthly charge ---- */
ALTER PROCEDURE [dbo].[sp_tb_member_fee_gen]
(
     @MemberID   VARCHAR(100) = NULL
    ,@MemberFeeID VARCHAR(100) = NULL
    ,@MonthId    VARCHAR(100) = NULL
    ,@TransDate  VARCHAR(100) = NULL
    ,@Amount     VARCHAR(100) = NULL
    ,@CompanyId  VARCHAR(100) = NULL
)
AS
-- Exec sp_tb_member_fee_gen @MonthID=142, @TransDate='2026-10-01', @CompanyID=1
BEGIN
    BEGIN TRAN

    INSERT INTO tb_member_monthly_fee
        (MemberID, FeeSlabID, MonthID, TransDate, Credit, Debit, TransType, SupportId, PostDate, AccountID, Locked)
    SELECT a.memberId, b.FeeSlabId, @MonthID, b.StartingDate, '0', b.Amount, '3', '21', @TransDate, '', '1'
    FROM tb_member_mst a
    CROSS JOIN
    (
        SELECT a.MonthID, b.Amount, a.StartingDate, b.FeeSlabId
        FROM Month_Detail a
        JOIN tb_member_monthly_fee_slab b
          ON (a.StartingDate >= b.SDate AND a.EndingDate <= b.EDate)
        WHERE a.MonthID = @MonthId AND b.CompanyID = @CompanyID
    ) b
    WHERE a.Status = '0'
      AND a.DughterOfJamat = '0'                       -- Member only (not DOJ, not Overseas)
      AND a.CompanyID = @CompanyId                     -- this company's members only
      AND (a.memberID = @MemberID OR @MemberID = '' OR @MemberID = '0' OR @MemberID IS NULL)
      AND NOT EXISTS                                   -- already charged for this month (monthly or arrears row)
          (SELECT 1                                    -- matched by the charge DATE: old rows carry a MonthID that no
           FROM tb_member_monthly_fee f                -- longer matches Month_Detail (one higher than the date's month)
           JOIN Month_Detail md ON md.MonthID = @MonthId
           WHERE f.MemberID = a.memberId
             AND f.TransDate >= md.StartingDate
             AND f.TransDate <= md.EndingDate
             AND f.TransType = '3'
             AND f.SupportId = '21'
             AND f.Debit > 0)

    IF @@ERROR != 0
    BEGIN
        ROLLBACK TRAN;
        THROW 99999, 'An error has occurred inserting data into the table. ', 1;
        RETURN 99999
    END
    ELSE
    BEGIN
        COMMIT TRAN
        RETURN 0
    END
END
GO


/* ---- 2a. Arrears of a new member (child) - Member type only ---- */
ALTER PROCEDURE [dbo].[sp_tb_member_fee_gen_of_new]
(@MemberID VARCHAR(100))
AS
BEGIN
BEGIN TRAN
INSERT INTO tb_member_monthly_fee
   (MemberID,FeeSlabID,MonthID,TransDate, Credit,Debit,TransType,SupportId,PostDate,AccountID,Locked)
SELECT MemberIDAlot,FeeSlabID,monthID,TransDate1,0,SUM(ISNULL(AmountofLastDues,0)),'3','21',CAST(GETDATE() AS DATE),'','1'
FROM
(SELECT *
  ,NoOfMonths=CASE WHEN x.age18dt<='2011-01-01' THEN
       CASE WHEN SDate>=Age18Dt AND EDate<CAST (GETDATE() AS DATE) THEN
      DATEDIFF(Month,SDate,EDate)+1 ELSE
       CASE WHEN SDate>=Age18Dt AND EDate=CAST (GETDATE() AS DATE) THEN
      DATEDIFF(Month,SDate,EDate)+1
      ELSE '0' END END
   ELSE
   CASE WHEN x.age18dt>='2011-01-01' THEN
       CASE WHEN SDate<=Age18Dt AND EDate>=Age18Dt
       THEN DATEDIFF(Month,Age18Dt,EDate)+1 ELSE
       CASE WHEN SDate>=Age18Dt AND EDate=CAST (GETDATE() AS DATE) THEN
      DATEDIFF(Month,SDate,EDate)+1
      ELSE '0' END END
  ELSE '0' END END
  ,AmountofLastDues=ISNULL(CASE WHEN x.age18dt<='2011-01-01' THEN
       CASE WHEN SDate>=Age18Dt AND EDate<CAST (GETDATE() AS DATE) THEN
      DATEDIFF(Month,SDate,EDate)+1 ELSE
       CASE WHEN SDate>=Age18Dt AND EDate=CAST (GETDATE() AS DATE) THEN
      DATEDIFF(Month,SDate,EDate)+1
      ELSE '0' END END
   ELSE
   CASE WHEN x.age18dt>='2011-01-01' THEN
       CASE WHEN SDate<=Age18Dt AND EDate>=Age18Dt
       THEN DATEDIFF(Month,Age18Dt,EDate)+1 ELSE
       CASE WHEN SDate>=Age18Dt AND EDate=CAST (GETDATE() AS DATE) THEN
      DATEDIFF(Month,SDate,EDate)+1
      ELSE '0' END END
  ELSE '0' END END,0)*Amount
  ,monthID=(SELECT TOP 1 MonthID FROM Month_Detail
WHERE CAST(GETDATE() AS DATE) BETWEEN StartingDate AND EndingDate)
  ,TransDate1=(SELECT TOP 1 StartingDate FROM Month_Detail
WHERE CAST(GETDATE() AS DATE) BETWEEN StartingDate AND EndingDate)
FROM
(SELECT a.FeeSlabId
  ,Amount
  ,SDate
  ,EDate=CASE WHEN EDate > CAST (GETDATE() AS DATE) THEN
      CAST (GETDATE() AS DATE) ELSE EDate END
  ,TransDate=CAST(GETDATE() AS DATE)
  ,Age18
  ,Age18Dt
  ,b.MemberIDAlot
  ,b.memberChildId
FROM tb_member_monthly_fee_slab a
CROSS JOIN tb_member_child_det b
WHERE (SDate<Age18Dt OR EDate>Age18Dt OR EDate<Age18Dt)
AND b.Gender=0 AND Age18>=18
AND (b.MemberIDAlot=@MemberID)
AND EXISTS (SELECT 1 FROM tb_member_mst m                     -- Member type only
            WHERE m.memberId = b.MemberIDAlot AND m.DughterOfJamat = '0')
)x
WHERE EDate !< Age18Dt)xx
GROUP BY MemberIDAlot,memberChildId,Age18Dt,monthID,TransDate1,FeeSlabID
ORDER BY MemberIDAlot
IF @@error != 0
    BEGIN
        ROLLBACK TRAN;
        THROW 99999, 'An error has occurred inserting data into the table. ',1;
        RETURN 99999
    END
    ELSE
    BEGIN
     COMMIT TRAN
    RETURN 0
    END
END
GO


/* ---- 2b. Arrears of a member who turned 18 - Member type only ---- */
ALTER PROCEDURE [dbo].[sp_tb_member_fee_gen_of_new_member]
(@MemberID VARCHAR(100))
AS
BEGIN
BEGIN TRAN
INSERT INTO tb_member_monthly_fee
   (MemberID,FeeSlabID,MonthID,TransDate, Credit,Debit,TransType,SupportId,PostDate,AccountID,Locked)
SELECT MemberID,FeeSlabID,monthID,TransDate1,0,SUM(ISNULL(AmountofLastDues,0)),'3','21',CAST(GETDATE() AS DATE),'','1'
FROM
(SELECT *
  ,NoOfMonths=CASE WHEN x.age18dt<='2011-01-01' THEN
       CASE WHEN SDate>=Age18Dt AND EDate<CAST (GETDATE() AS DATE) THEN
      DATEDIFF(Month,SDate,EDate)+1 ELSE
       CASE WHEN SDate>=Age18Dt AND EDate=CAST (GETDATE() AS DATE) THEN
      DATEDIFF(Month,SDate,EDate)+1
      ELSE '0' END END
   ELSE
   CASE WHEN x.age18dt>='2011-01-01' THEN
       CASE WHEN SDate<=Age18Dt AND EDate>=Age18Dt
       THEN DATEDIFF(Month,Age18Dt,EDate)+1 ELSE
       CASE WHEN SDate>=Age18Dt AND EDate=CAST (GETDATE() AS DATE) THEN
      DATEDIFF(Month,SDate,EDate)+1
      ELSE '0' END END
  ELSE '0' END END
  ,AmountofLastDues=ISNULL(CASE WHEN x.age18dt<='2011-01-01' THEN
       CASE WHEN SDate>=Age18Dt AND EDate<CAST (GETDATE() AS DATE) THEN
      DATEDIFF(Month,SDate,EDate)+1 ELSE
       CASE WHEN SDate>=Age18Dt AND EDate=CAST (GETDATE() AS DATE) THEN
      DATEDIFF(Month,SDate,EDate)+1
      ELSE '0' END END
   ELSE
   CASE WHEN x.age18dt>='2011-01-01' THEN
       CASE WHEN SDate<=Age18Dt AND EDate>=Age18Dt
       THEN DATEDIFF(Month,Age18Dt,EDate)+1 ELSE
       CASE WHEN SDate>=Age18Dt AND EDate=CAST (GETDATE() AS DATE) THEN
      DATEDIFF(Month,SDate,EDate)+1
      ELSE '0' END END
  ELSE '0' END END,0)*Amount
  ,monthID=(SELECT TOP 1 MonthID FROM Month_Detail
WHERE CAST(GETDATE() AS DATE) BETWEEN StartingDate AND EndingDate)
  ,TransDate1=(SELECT TOP 1 StartingDate FROM Month_Detail
WHERE CAST(GETDATE() AS DATE) BETWEEN StartingDate AND EndingDate)
FROM
(
SELECT a.FeeSlabId
  ,Amount
  ,SDate
  ,EDate=CASE WHEN EDate > CAST (GETDATE() AS DATE) THEN
      CAST (GETDATE() AS DATE) ELSE EDate END
  ,TransDate=CAST(GETDATE() AS DATE)
  ,Age18
  ,Age18Dt
  ,MemberID=b.memberId
FROM tb_member_monthly_fee_slab a
CROSS JOIN tb_member_mst b
WHERE (a.SDate<Age18Dt OR a.EDate>Age18Dt OR a.EDate<Age18Dt)
AND b.Gender=0 AND b.Age18>=18
AND b.DughterOfJamat = '0'                                    -- Member type only
AND (b.MemberID=@MemberID)
)x
WHERE EDate !< Age18Dt)xx
GROUP BY MemberID,Age18Dt,monthID,TransDate1,FeeSlabID
ORDER BY MemberID

IF @@error != 0
    BEGIN
        ROLLBACK TRAN;
        THROW 99999, 'An error has occurred inserting data into the table. ',1;
        RETURN 99999
    END
    ELSE
    BEGIN
     COMMIT TRAN
    RETURN 0
    END
END
GO


/* ---- 3. Automatic monthly run ---- */
CREATE OR ALTER PROCEDURE [dbo].[sp_tb_member_fee_gen_auto]
(
     @CompanyId VARCHAR(100) = '1'
    ,@ForDate   DATE = NULL            -- default: today
)
AS
BEGIN
    SET NOCOUNT ON;

    IF @ForDate IS NULL SET @ForDate = CAST(GETDATE() AS DATE);

    DECLARE @MonthId INT, @Msg NVARCHAR(400);

    SELECT TOP 1 @MonthId = MonthID
    FROM Month_Detail
    WHERE @ForDate BETWEEN StartingDate AND EndingDate;

    IF @MonthId IS NULL
    BEGIN
        SET @Msg = N'Monthly fee NOT generated: Month_Detail has no month for ' + CONVERT(NVARCHAR(10), @ForDate, 120) + N'. Add the month and run again.';
        RAISERROR(@Msg, 16, 1);
        RETURN 1;
    END

    IF NOT EXISTS (SELECT 1
                   FROM Month_Detail a
                   JOIN tb_member_monthly_fee_slab b ON (a.StartingDate >= b.SDate AND a.EndingDate <= b.EDate)
                   WHERE a.MonthID = @MonthId AND b.CompanyID = @CompanyId)
    BEGIN
        SET @Msg = N'Monthly fee NOT generated: no fee slab covers the month of ' + CONVERT(NVARCHAR(10), @ForDate, 120) + N'. Add a slab (SQL/monthly_fee_auto.sql, step 0) and run again.';
        RAISERROR(@Msg, 16, 1);
        RETURN 2;
    END

    DECLARE @Post VARCHAR(10) = CONVERT(VARCHAR(10), @ForDate, 120);

    -- members that already have a charge for this month are skipped inside the procedure
    EXEC dbo.sp_tb_member_fee_gen
         @MemberID = NULL, @MonthId = @MonthId, @TransDate = @Post, @Amount = NULL, @CompanyId = @CompanyId;

    SELECT MonthID = @MonthId,
           MembersChargedThisMonth = COUNT(DISTINCT f.MemberID)
    FROM tb_member_monthly_fee f
    JOIN Month_Detail md ON md.MonthID = @MonthId
    WHERE f.TransDate >= md.StartingDate AND f.TransDate <= md.EndingDate
      AND f.TransType = '3' AND f.SupportId = '21' AND f.Debit > 0;

    RETURN 0;
END
GO


/* ---- 4. SQL Agent job: every day at 01:00 (the first run of a month creates that month's charge) ----
   Nothing is charged twice. If the server was down on the 1st, the next day's run catches up.
   Run this part only after step 0 (fee slab) is done, otherwise the job fails every day with a clear message. */
USE msdb;
GO

DECLARE @db SYSNAME = N'ksvjClone';     -- the website's database

IF NOT EXISTS (SELECT 1 FROM msdb.dbo.sysjobs WHERE name = N'KSVJ - Monthly member fee')
BEGIN
    EXEC msdb.dbo.sp_add_job
         @job_name = N'KSVJ - Monthly member fee',
         @enabled = 1,
         @description = N'Creates the monthly fee charge of the current month for active Member-type members (once per month).';

    EXEC msdb.dbo.sp_add_jobstep
         @job_name = N'KSVJ - Monthly member fee',
         @step_name = N'Generate monthly fee',
         @subsystem = N'TSQL',
         @database_name = @db,
         @command = N'EXEC dbo.sp_tb_member_fee_gen_auto @CompanyId = ''1'';';

    EXEC msdb.dbo.sp_add_jobschedule
         @job_name = N'KSVJ - Monthly member fee',
         @name = N'Daily 01:00',
         @freq_type = 4,              -- daily
         @freq_interval = 1,
         @active_start_time = 010000; -- 01:00:00

    EXEC msdb.dbo.sp_add_jobserver
         @job_name = N'KSVJ - Monthly member fee',
         @server_name = N'(local)';
END
GO


/* ---- Checks (read only) ---- */
USE ksvjClone;   -- same database name as above
GO

-- months in Month_Detail around today
SELECT MonthID, StartingDate, EndingDate
FROM Month_Detail
WHERE StartingDate >= DATEADD(MONTH, -3, GETDATE()) AND StartingDate <= DATEADD(MONTH, 3, GETDATE())
ORDER BY StartingDate;

-- fee slabs
SELECT * FROM tb_member_monthly_fee_slab ORDER BY SDate;

-- members charged per month (by charge date). A month with no row was never generated.
SELECT YEAR(TransDate) AS Yr, MONTH(TransDate) AS Mth, COUNT(DISTINCT MemberID) AS MembersCharged, SUM(Debit) AS TotalDebit
FROM tb_member_monthly_fee
WHERE TransType = '3' AND SupportId = '21' AND Debit > 0 AND TransDate >= '2025-10-01'
GROUP BY YEAR(TransDate), MONTH(TransDate)
ORDER BY Yr, Mth;
