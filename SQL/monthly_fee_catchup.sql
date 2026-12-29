/* ==========================================================================
   Monthly member fee - automatic catch-up + generation log
   Run once on the website database (KSVJClone). Safe to run again. Needs SQL\monthly_fee_auto.sql to have been run before
   (it uses sp_tb_member_fee_gen, which skips a member who already has the charge of that month, so nothing is charged twice).

   Adds
     table      tb_member_fee_gen_log      one row for every month the automatic run created charges for (or could not)
     procedure  sp_tb_member_fee_gen_auto  REPLACED: it now runs every month from the one after the last charged month up to
                                           the month of today (a month counts from its 1st), not only today's month. If the
                                           fee was last generated for July and today is in October, one run creates the
                                           missing months in order. Months before the last charged month are never touched.
     procedure  sp_tb_member_fee_gen_log_sel   the log for the screen / checks
   The website calls the procedure once a day on the first staff page view (App_Code\clsMemberFeeAuto.cs); the SQL Agent
   job of monthly_fee_auto.sql (if you created it) calls the same procedure.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---- fee slab from 2026 (the amount of a month is the slab that covers the whole month) ----
   The newest slab ended 2025-12-31, so no month of 2026 could be charged. When no slab reaches 2026 the newest slab
   (company 1, support 21, monthly fee) of the same amount 75 is simply extended to 2099-12-31 (no second row with the same
   amount); only if the newest slab has another amount a new slab of 75 is added from 2026-01-01.
   To change the amount for particular months later: end the current slab the day before (UPDATE EDate) and add a new slab
   row for the new period; the monthly run charges each month with the slab that covers it. */
IF NOT EXISTS (SELECT 1 FROM dbo.tb_member_monthly_fee_slab WHERE CompanyID = 1 AND SupportID = 21 AND EDate >= '2026-01-01')
BEGIN
    DECLARE @LastSlab int = (SELECT TOP 1 FeeSlabId FROM dbo.tb_member_monthly_fee_slab
                             WHERE CompanyID = 1 AND SupportID = 21 ORDER BY EDate DESC, SDate DESC);

    IF @LastSlab IS NOT NULL AND EXISTS (SELECT 1 FROM dbo.tb_member_monthly_fee_slab WHERE FeeSlabId = @LastSlab AND Amount = 75)
        UPDATE dbo.tb_member_monthly_fee_slab SET EDate = '2099-12-31' WHERE FeeSlabId = @LastSlab;
    ELSE
        INSERT INTO dbo.tb_member_monthly_fee_slab (CompanyID, SupportID, Amount, LateCharges, SDate, EDate)
        VALUES (1, 21, 75, 0, '2026-01-01', '2099-12-31');
END
GO

IF OBJECT_ID('dbo.tb_member_fee_gen_log', 'U') IS NULL
CREATE TABLE dbo.tb_member_fee_gen_log
(
     LogId          int IDENTITY(1,1) NOT NULL CONSTRAINT PK_tb_member_fee_gen_log PRIMARY KEY
    ,RunOn          datetime      NOT NULL CONSTRAINT DF_tb_member_fee_gen_log_RunOn DEFAULT (GETDATE())
    ,Source         varchar(20)   NOT NULL      -- Website / Job / Manual
    ,CompanyId      varchar(20)   NULL
    ,MonthId        int           NULL
    ,MonthStart     date          NULL          -- first day of the month that was charged
    ,MembersCharged int           NOT NULL CONSTRAINT DF_tb_member_fee_gen_log_Cnt DEFAULT (0)
    ,TotalAmount    decimal(18,2) NOT NULL CONSTRAINT DF_tb_member_fee_gen_log_Amt DEFAULT (0)
    ,Status         varchar(20)   NOT NULL      -- created / month added / no slab / no month / error
    ,Message        nvarchar(500) NULL
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_tb_member_fee_gen_log_RunOn' AND object_id = OBJECT_ID('dbo.tb_member_fee_gen_log'))
    CREATE INDEX IX_tb_member_fee_gen_log_RunOn ON dbo.tb_member_fee_gen_log (RunOn DESC);
GO

/* ---- Month_Detail: add a month by itself when it has arrived and is not in the table ----
   Adds every missing month from the one after the newest Month_Detail month up to the month of the date (and the month of
   the date itself if it is missing). Same layout as the existing rows: MonthName 'Aug-2026', Year = calendar year,
   MonthOrder = month number. Every month added is written to tb_member_fee_gen_log (status 'month added'). */
IF OBJECT_ID('dbo.sp_Month_Detail_ensure', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Month_Detail_ensure AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Month_Detail_ensure
(
     @ForDate DATE        = NULL           -- default: today
    ,@Source  VARCHAR(20) = 'Job'
)
AS
BEGIN
    SET NOCOUNT ON;
    IF @ForDate IS NULL SET @ForDate = CAST(GETDATE() AS DATE);

    DECLARE @Target DATE = CONVERT(date, DATEADD(MONTH, DATEDIFF(MONTH, 0, @ForDate), 0));
    DECLARE @Next   DATE = (SELECT CONVERT(date, DATEADD(MONTH, DATEDIFF(MONTH, 0, MAX(StartingDate)) + 1, 0))
                            FROM dbo.Month_Detail WHERE StartingDate IS NOT NULL);
    IF @Next IS NULL SET @Next = @Target;

    -- months between the newest one in the table and the target month; the target month itself even when it is before the newest
    DECLARE @d DATE = CASE WHEN @Next <= @Target THEN @Next ELSE @Target END;
    DECLARE @MonthId int, @Name varchar(50);

    WHILE @d <= @Target
    BEGIN
        IF NOT EXISTS (SELECT 1 FROM dbo.Month_Detail WHERE StartingDate >= @d AND StartingDate < DATEADD(MONTH, 1, @d))
        BEGIN
            SET @Name = SUBSTRING('JanFebMarAprMayJunJulAugSepOctNovDec', (MONTH(@d) - 1) * 3 + 1, 3) + '-' + CONVERT(varchar(4), YEAR(@d));

            INSERT INTO dbo.Month_Detail ([Year], MonthName, StartingDate, EndingDate, MonthOrder)
            VALUES (CONVERT(varchar(4), YEAR(@d)), @Name, @d, DATEADD(DAY, -1, DATEADD(MONTH, 1, @d)), MONTH(@d));
            SET @MonthId = SCOPE_IDENTITY();

            INSERT INTO dbo.tb_member_fee_gen_log (Source, MonthId, MonthStart, Status, Message)
            VALUES (@Source, @MonthId, @d, 'month added', 'Month_Detail had no ' + @Name + ': added it.');
        END
        SET @d = DATEADD(MONTH, 1, @d);
    END
END
GO

IF OBJECT_ID('dbo.sp_tb_member_fee_gen_auto', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_tb_member_fee_gen_auto AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_tb_member_fee_gen_auto
(
     @CompanyId VARCHAR(100) = '1'
    ,@ForDate   DATE         = NULL           -- default: today
    ,@Source    VARCHAR(20)  = 'Job'          -- Website / Job / Manual (only written to the log)
)
AS
BEGIN
    SET NOCOUNT ON;
    IF @ForDate IS NULL SET @ForDate = CAST(GETDATE() AS DATE);

    -- a new month that is not in Month_Detail yet is added first
    EXEC dbo.sp_Month_Detail_ensure @ForDate = @ForDate, @Source = @Source;

    -- the last month that was really generated: a month where at least half of the active Member-type members are charged
    -- (a few stray charges, e.g. arrears of one new member, do not count as "generated")
    DECLARE @Eligible int, @Last DATE;
    SELECT @Eligible = COUNT(*) FROM dbo.tb_member_mst m
    WHERE CONVERT(varchar(20), m.CompanyID) = @CompanyId AND m.Status = '0' AND m.DughterOfJamat = '0';

    SELECT @Last = MAX(d.StartingDate)
    FROM dbo.Month_Detail d
    WHERE d.StartingDate <= @ForDate
      AND (SELECT COUNT(DISTINCT f.MemberID)
           FROM dbo.tb_member_monthly_fee f
           JOIN dbo.tb_member_mst m ON m.memberId = f.MemberID
           WHERE CONVERT(varchar(20), m.CompanyID) = @CompanyId
             AND f.TransType = '3' AND f.SupportId = '21' AND f.Debit > 0
             AND f.TransDate >= d.StartingDate AND f.TransDate <= d.EndingDate) * 2 >= @Eligible;

    -- months to run: every month that has started, after the last charged one, plus today's month
    -- (today's month is checked again so a member added meanwhile is charged; nobody is charged twice)
    DECLARE @Months TABLE (Seq int IDENTITY(1,1), MonthID int, StartingDate date, EndingDate date);
    INSERT INTO @Months (MonthID, StartingDate, EndingDate)
    SELECT d.MonthID, d.StartingDate, d.EndingDate
    FROM dbo.Month_Detail d
    WHERE d.StartingDate <= @ForDate
      AND ( @ForDate BETWEEN d.StartingDate AND d.EndingDate
            OR (@Last IS NOT NULL AND d.StartingDate > @Last) )
    ORDER BY d.StartingDate;

    IF NOT EXISTS (SELECT 1 FROM @Months)
    BEGIN
        INSERT INTO dbo.tb_member_fee_gen_log (Source, CompanyId, Status, Message)
        VALUES (@Source, @CompanyId, 'no month', 'Month_Detail has no month for ' + CONVERT(varchar(10), @ForDate, 120) + '. Add the months and run again.');
        RAISERROR('Monthly fee NOT generated: Month_Detail has no month for the date. Add the months and run again.', 16, 1);
        RETURN 1;
    END

    DECLARE @i int = 1, @n int = (SELECT COUNT(*) FROM @Months);
    DECLARE @MonthId int, @From date, @To date, @Before int, @After int, @Amt decimal(18,2), @Post varchar(10), @Msg nvarchar(500), @Failed int = 0;
    SET @Post = CONVERT(varchar(10), @ForDate, 120);

    WHILE @i <= @n
    BEGIN
        SELECT @MonthId = MonthID, @From = StartingDate, @To = EndingDate FROM @Months WHERE Seq = @i;

        IF NOT EXISTS (SELECT 1
                       FROM dbo.Month_Detail a
                       JOIN dbo.tb_member_monthly_fee_slab b ON (a.StartingDate >= b.SDate AND a.EndingDate <= b.EDate)
                       WHERE a.MonthID = @MonthId AND CONVERT(varchar(20), b.CompanyID) = @CompanyId)
        BEGIN
            SET @Failed = @Failed + 1;
            IF NOT EXISTS (SELECT 1 FROM dbo.tb_member_fee_gen_log        -- the same problem is written once a day, not at every retry
                           WHERE CompanyId = @CompanyId AND MonthId = @MonthId AND Status = 'no slab' AND RunOn >= DATEADD(DAY, -1, GETDATE()))
                INSERT INTO dbo.tb_member_fee_gen_log (Source, CompanyId, MonthId, MonthStart, Status, Message)
                VALUES (@Source, @CompanyId, @MonthId, @From, 'no slab', 'No fee slab covers this month. Add a slab (monthly_fee_auto.sql, step 0).');
        END
        ELSE
        BEGIN
            BEGIN TRY
                SELECT @Before = COUNT(*), @Amt = ISNULL(SUM(CONVERT(decimal(18,2), f.Debit)), 0)
                FROM dbo.tb_member_monthly_fee f
                JOIN dbo.tb_member_mst m ON m.memberId = f.MemberID
                WHERE CONVERT(varchar(20), m.CompanyID) = @CompanyId
                  AND f.TransType = '3' AND f.SupportId = '21' AND f.Debit > 0
                  AND f.TransDate >= @From AND f.TransDate <= @To;

                EXEC dbo.sp_tb_member_fee_gen @MemberID = NULL, @MonthId = @MonthId, @TransDate = @Post, @Amount = NULL, @CompanyId = @CompanyId;

                DECLARE @Added int, @AddedAmt decimal(18,2);
                SELECT @After = COUNT(*), @AddedAmt = ISNULL(SUM(CONVERT(decimal(18,2), f.Debit)), 0)
                FROM dbo.tb_member_monthly_fee f
                JOIN dbo.tb_member_mst m ON m.memberId = f.MemberID
                WHERE CONVERT(varchar(20), m.CompanyID) = @CompanyId
                  AND f.TransType = '3' AND f.SupportId = '21' AND f.Debit > 0
                  AND f.TransDate >= @From AND f.TransDate <= @To;

                SET @Added = @After - @Before;
                IF @Added > 0       -- nothing new = already generated: not logged again
                    INSERT INTO dbo.tb_member_fee_gen_log (Source, CompanyId, MonthId, MonthStart, MembersCharged, TotalAmount, Status, Message)
                    VALUES (@Source, @CompanyId, @MonthId, @From, @Added, @AddedAmt - @Amt, 'created',
                            'Charged ' + CONVERT(varchar(10), @Added) + ' member(s) for the month starting ' + CONVERT(varchar(10), @From, 120) + '.');
            END TRY
            BEGIN CATCH
                SET @Failed = @Failed + 1;
                SET @Msg = LEFT(ERROR_MESSAGE(), 500);
                IF NOT EXISTS (SELECT 1 FROM dbo.tb_member_fee_gen_log
                               WHERE CompanyId = @CompanyId AND MonthId = @MonthId AND Status = 'error' AND Message = @Msg AND RunOn >= DATEADD(DAY, -1, GETDATE()))
                    INSERT INTO dbo.tb_member_fee_gen_log (Source, CompanyId, MonthId, MonthStart, Status, Message)
                    VALUES (@Source, @CompanyId, @MonthId, @From, 'error', @Msg);
            END CATCH
        END

        SET @i = @i + 1;
    END

    -- what this run did (one row per month created in this run)
    SELECT TOP (@n) l.LogId, l.RunOn, l.MonthStart, l.MembersCharged, l.TotalAmount, l.Status, l.Message
    FROM dbo.tb_member_fee_gen_log l
    WHERE l.Source = @Source AND l.CompanyId = @CompanyId AND l.RunOn >= DATEADD(SECOND, -60, GETDATE())
    ORDER BY l.LogId DESC;

    IF @Failed > 0
    BEGIN
        RAISERROR('Monthly fee: some months could not be generated - see tb_member_fee_gen_log.', 16, 1);
        RETURN 2;
    END
    RETURN 0;
END
GO

IF OBJECT_ID('dbo.sp_tb_member_fee_gen_log_sel', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_tb_member_fee_gen_log_sel AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_tb_member_fee_gen_log_sel
(
     @CompanyId VARCHAR(100) = '1'
    ,@Top       INT          = 200
)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (@Top) LogId, RunOn, Source, MonthStart, MembersCharged, TotalAmount, Status, Message
    FROM dbo.tb_member_fee_gen_log
    WHERE CompanyId = @CompanyId OR CompanyId IS NULL
    ORDER BY LogId DESC;
END
GO

/* ---------------------------------------------------------------- run it now (creates the missing months) and look at the log
   Un-comment the next line to do the catch-up straight away from SSMS instead of waiting for the website:

   EXEC dbo.sp_tb_member_fee_gen_auto @CompanyId = '1', @Source = 'Manual';
*/
EXEC dbo.sp_tb_member_fee_gen_log_sel @CompanyId = '1', @Top = 50;
GO

-- months charged (by charge date), to compare before / after
SELECT YEAR(TransDate) AS Yr, MONTH(TransDate) AS Mth, COUNT(DISTINCT MemberID) AS MembersCharged, SUM(Debit) AS TotalDebit
FROM dbo.tb_member_monthly_fee
WHERE TransType = '3' AND SupportId = '21' AND Debit > 0 AND TransDate >= '2026-01-01'
GROUP BY YEAR(TransDate), MONTH(TransDate)
ORDER BY Yr, Mth;
GO

SET NOEXEC OFF;
GO
