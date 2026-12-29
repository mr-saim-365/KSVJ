/* ==========================================================================
   Generate the monthly fee of ONE member from a chosen month up to today
   (Donation History page -> "Generate fee from month").
   Use case: a member was Overseas (no fee) and is changed back to Member late, e.g. he came back in January but the type is
   corrected in June: the automatic run only creates the current month, so the months January-May are generated here.
   Rules: active Member-type member only (not DOJ / Overseas / inactive); each month is charged with the fee slab that covers it;
   a month the member already has is skipped (nobody is charged twice); months from the 1st of the chosen month up to today.
   Needs monthly_fee_catchup.sql (sp_Month_Detail_ensure, tb_member_fee_gen_log). Run once on KSVJClone; safe to run again.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

-- the log can say which member a row is about
IF COL_LENGTH('dbo.tb_member_fee_gen_log', 'MemberId') IS NULL
    ALTER TABLE dbo.tb_member_fee_gen_log ADD MemberId int NULL;
GO

IF OBJECT_ID('dbo.sp_tb_member_fee_gen_member', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_tb_member_fee_gen_member AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_tb_member_fee_gen_member
(
     @MemberID  INT
    ,@FromDate  DATE
    ,@CompanyId VARCHAR(100) = '1'
    ,@Source    VARCHAR(20)  = 'Manual'
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Today DATE = CAST(GETDATE() AS DATE), @Msg NVARCHAR(400), @No varchar(50);

    SELECT @No = m.MemberShipNo
    FROM dbo.tb_member_mst m
    WHERE m.memberId = @MemberID AND CONVERT(varchar(20), m.CompanyID) = @CompanyId AND m.del = '0'
      AND m.Status = '0' AND m.DughterOfJamat = '0';

    IF @No IS NULL
    BEGIN
        RAISERROR('The monthly fee is charged only to active Member-type members (this member is Overseas, DOJ, inactive or not found).', 16, 1);
        RETURN 1;
    END

    IF @FromDate IS NULL OR @FromDate > @Today OR @FromDate < '2011-01-01'
    BEGIN
        RAISERROR('Choose the starting month: not in the future and not before 2011.', 16, 1);
        RETURN 2;
    END

    EXEC dbo.sp_Month_Detail_ensure @ForDate = @Today, @Source = @Source;

    DECLARE @FirstMonth DATE = CONVERT(date, DATEADD(MONTH, DATEDIFF(MONTH, 0, @FromDate), 0));
    DECLARE @Months TABLE (Seq int IDENTITY(1,1), MonthID int, StartingDate date, EndingDate date);
    INSERT INTO @Months (MonthID, StartingDate, EndingDate)
    SELECT MonthID, StartingDate, EndingDate FROM dbo.Month_Detail
    WHERE StartingDate >= @FirstMonth AND StartingDate <= @Today ORDER BY StartingDate;

    DECLARE @i int = 1, @n int = (SELECT COUNT(*) FROM @Months);
    DECLARE @MonthId int, @From date, @To date, @Post varchar(10) = CONVERT(varchar(10), @Today, 120);
    DECLARE @Created int = 0, @Already int = 0, @NoSlab int = 0, @Amount decimal(18,2) = 0, @A1 decimal(18,2), @A2 decimal(18,2), @C1 int, @C2 int;
    DECLARE @MemberText varchar(20) = CONVERT(varchar(20), @MemberID);

    WHILE @i <= @n
    BEGIN
        SELECT @MonthId = MonthID, @From = StartingDate, @To = EndingDate FROM @Months WHERE Seq = @i;

        SELECT @C1 = COUNT(*), @A1 = ISNULL(SUM(CONVERT(decimal(18,2), Debit)), 0)
        FROM dbo.tb_member_monthly_fee
        WHERE MemberID = @MemberID AND TransType = '3' AND SupportId = '21' AND Debit > 0 AND TransDate >= @From AND TransDate <= @To;

        IF @C1 > 0
            SET @Already = @Already + 1;
        ELSE IF NOT EXISTS (SELECT 1 FROM dbo.Month_Detail a
                            JOIN dbo.tb_member_monthly_fee_slab b ON (a.StartingDate >= b.SDate AND a.EndingDate <= b.EDate)
                            WHERE a.MonthID = @MonthId AND CONVERT(varchar(20), b.CompanyID) = @CompanyId)
            SET @NoSlab = @NoSlab + 1;
        ELSE
        BEGIN
            EXEC dbo.sp_tb_member_fee_gen @MemberID = @MemberText, @MonthId = @MonthId, @TransDate = @Post, @Amount = NULL, @CompanyId = @CompanyId;

            SELECT @C2 = COUNT(*), @A2 = ISNULL(SUM(CONVERT(decimal(18,2), Debit)), 0)
            FROM dbo.tb_member_monthly_fee
            WHERE MemberID = @MemberID AND TransType = '3' AND SupportId = '21' AND Debit > 0 AND TransDate >= @From AND TransDate <= @To;

            IF @C2 > @C1 BEGIN SET @Created = @Created + 1; SET @Amount = @Amount + (@A2 - @A1); END
        END

        SET @i = @i + 1;
    END

    IF @Created > 0
        INSERT INTO dbo.tb_member_fee_gen_log (Source, CompanyId, MemberId, MonthStart, MembersCharged, TotalAmount, Status, Message)
        VALUES (@Source, @CompanyId, @MemberID, @FirstMonth, 1, @Amount, 'created',
                'Member ' + @No + ': fee generated for ' + CONVERT(varchar(10), @Created) + ' month(s) from ' + CONVERT(varchar(10), @FirstMonth, 120) + '.');

    IF @NoSlab > 0
        INSERT INTO dbo.tb_member_fee_gen_log (Source, CompanyId, MemberId, MonthStart, Status, Message)
        VALUES (@Source, @CompanyId, @MemberID, @FirstMonth, 'no slab',
                'Member ' + @No + ': ' + CONVERT(varchar(10), @NoSlab) + ' month(s) have no fee slab, not generated.');

    SELECT MonthsGenerated = @Created, TotalAmount = @Amount, MonthsAlreadyCharged = @Already, MonthsWithoutSlab = @NoSlab;
END
GO

SET NOEXEC OFF;
GO
