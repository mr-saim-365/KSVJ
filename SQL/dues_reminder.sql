/* ==========================================================================
   Dues Reminders (Setup -> Member -> Dues Reminders)
   Run once on the website database (KSVJClone). Safe to run again. BACK UP FIRST.
   Adds: table tb_member_reminder, procedures sp_tb_member_reminder_sel / _start / _finish / _log, menu entry.
   Nothing that exists is changed and no email is sent by this script.

   Dues = SUM(Debit) - SUM(Credit) of the monthly fee (SupportId 21, TransType 3), the same rule as the Dashboard
   (dashboard_donations.sql). Only active Member-type members, not deleted and with no date of death.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.tb_member_reminder', 'U') IS NULL
CREATE TABLE dbo.tb_member_reminder
(
     ReminderId   int IDENTITY(1,1) NOT NULL CONSTRAINT PK_tb_member_reminder PRIMARY KEY
    ,CompanyId    varchar(20)    NOT NULL
    ,MemberId     int            NOT NULL
    ,Channel      varchar(20)    NOT NULL            -- Email (WhatsApp later)
    ,SentTo       varchar(300)   NULL
    ,DuesAmount   decimal(18,2)  NOT NULL            -- the dues at the moment of sending
    ,[Status]     varchar(20)    NOT NULL            -- Sending / Sent / Failed / Test mode
    ,ErrorMessage nvarchar(1000) NULL
    ,SentOn       datetime       NOT NULL CONSTRAINT DF_tb_member_reminder_SentOn DEFAULT (GETDATE())
    ,SentByUser   varchar(100)   NULL
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_tb_member_reminder_Member' AND object_id = OBJECT_ID('dbo.tb_member_reminder'))
    CREATE INDEX IX_tb_member_reminder_Member ON dbo.tb_member_reminder (MemberId, SentOn DESC) INCLUDE ([Status]);
GO

/* ---------------------------------------------------------------- members with dues (one member when @MemberID is given) */
IF OBJECT_ID('dbo.sp_tb_member_reminder_sel', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_tb_member_reminder_sel AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_tb_member_reminder_sel
(
     @CompanyID varchar(20)
    ,@MemberID  int = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Fee decimal(18,2) = (SELECT TOP 1 CONVERT(decimal(18,2), Amount) FROM dbo.tb_member_monthly_fee_slab
                                  WHERE CONVERT(varchar(20), CompanyID) = @CompanyID AND SupportID = 21
                                    AND SDate <= GETDATE() AND EDate >= CONVERT(date, GETDATE()) ORDER BY SDate DESC);

    SELECT m.memberId, m.MemberShipNo, m.MemberName, m.MemberFatherName, m.FamilyID, FamilyName = ISNULL(fam.FamilyName, '')
         , m.CellNo, EmailID = LTRIM(RTRIM(ISNULL(m.EmailID, '')))
         , d.Dues
         , MonthsDue = CASE WHEN @Fee > 0 THEN CONVERT(int, CEILING(d.Dues / @Fee)) ELSE 0 END     -- about: dues / the fee of today
         , LastReminderOn = l.SentOn
    FROM dbo.tb_member_mst m
    JOIN (SELECT x.MemberID, Dues = SUM(CONVERT(decimal(18,2), ISNULL(x.Debit, 0))) - SUM(CONVERT(decimal(18,2), ISNULL(x.Credit, 0)))
          FROM dbo.tb_member_monthly_fee x
          WHERE x.SupportId = 21 AND x.TransType = 3
          GROUP BY x.MemberID) d ON d.MemberID = m.memberId
    LEFT JOIN dbo.tb_member_family_mst fam ON fam.FamilyID = m.FamilyID
    OUTER APPLY (SELECT TOP 1 r.SentOn FROM dbo.tb_member_reminder r
                 WHERE r.MemberId = m.memberId AND r.[Status] = 'Sent' ORDER BY r.SentOn DESC) l
    WHERE CONVERT(varchar(20), m.CompanyID) = @CompanyID
      AND m.Status = '0' AND m.DughterOfJamat = '0' AND m.Del = '0'
      AND ISNULL(m.DeathOn, '19000101') <= '19000101'
      AND (@MemberID IS NULL OR m.memberId = @MemberID)
      AND d.Dues > 0
    ORDER BY d.Dues DESC, m.MemberName;
END
GO

/* ---------------------------------------------------------------- just before sending: checks again and reserves the reminder
   Result: OK (ReminderId, Dues, EmailID, MemberName, MemberShipNo) / NODUES / NOEMAIL / RECENT / BUSY
   Two users pressing Send at the same time cannot remind the same member twice (application lock per member). */
IF OBJECT_ID('dbo.sp_tb_member_reminder_start', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_tb_member_reminder_start AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_tb_member_reminder_start
(
     @CompanyID  varchar(20)
    ,@MemberID   int
    ,@Channel    varchar(20)  = 'Email'
    ,@Days       int          = 15
    ,@SentByUser varchar(100) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Result varchar(20) = 'NODUES', @Id int = 0, @Dues decimal(18,2) = 0,
            @Email varchar(300) = '', @Name nvarchar(300) = N'', @No varchar(100) = '', @Lock int, @Res nvarchar(255);

    BEGIN TRAN;

    SET @Res = N'member_reminder_' + CONVERT(nvarchar(20), @MemberID);
    EXEC @Lock = sys.sp_getapplock @Resource = @Res, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;

    IF @Lock < 0
        SET @Result = 'BUSY';
    ELSE
    BEGIN
        SELECT @Email = LTRIM(RTRIM(ISNULL(m.EmailID, ''))), @Name = ISNULL(m.MemberName, ''), @No = ISNULL(CONVERT(varchar(100), m.MemberShipNo), ''),
               @Dues = ISNULL((SELECT SUM(CONVERT(decimal(18,2), ISNULL(x.Debit, 0))) - SUM(CONVERT(decimal(18,2), ISNULL(x.Credit, 0)))
                               FROM dbo.tb_member_monthly_fee x
                               WHERE x.MemberID = m.memberId AND x.SupportId = 21 AND x.TransType = 3), 0)
        FROM dbo.tb_member_mst m
        WHERE m.memberId = @MemberID AND CONVERT(varchar(20), m.CompanyID) = @CompanyID
          AND m.Status = '0' AND m.DughterOfJamat = '0' AND m.Del = '0'
          AND ISNULL(m.DeathOn, '19000101') <= '19000101';

        IF @Dues <= 0
            SET @Result = 'NODUES';
        ELSE IF @Email = ''
            SET @Result = 'NOEMAIL';
        ELSE IF EXISTS (SELECT 1 FROM dbo.tb_member_reminder r
                        WHERE r.MemberId = @MemberID
                          AND ((r.[Status] = 'Sent' AND r.SentOn >= DATEADD(DAY, -@Days, GETDATE()))
                            OR (r.[Status] = 'Sending' AND r.SentOn >= DATEADD(HOUR, -1, GETDATE()))))
            SET @Result = 'RECENT';
        ELSE
        BEGIN
            INSERT INTO dbo.tb_member_reminder (CompanyId, MemberId, Channel, SentTo, DuesAmount, [Status], SentByUser)
            VALUES (@CompanyID, @MemberID, @Channel, @Email, @Dues, 'Sending', @SentByUser);
            SET @Id = SCOPE_IDENTITY();
            SET @Result = 'OK';
        END
    END

    COMMIT TRAN;

    SELECT Result = @Result, ReminderId = @Id, Dues = @Dues, EmailID = @Email, MemberName = @Name, MemberShipNo = @No;
END
GO

/* ---------------------------------------------------------------- after sending: Sent / Failed / Test mode */
IF OBJECT_ID('dbo.sp_tb_member_reminder_finish', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_tb_member_reminder_finish AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_tb_member_reminder_finish
(
     @ReminderId   int
    ,@Status       varchar(20)
    ,@ErrorMessage nvarchar(1000) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.tb_member_reminder SET [Status] = @Status, ErrorMessage = @ErrorMessage, SentOn = GETDATE()
    WHERE ReminderId = @ReminderId;
END
GO

/* ---------------------------------------------------------------- the reminders sent, with what each member paid since (from the day of the reminder) */
IF OBJECT_ID('dbo.sp_tb_member_reminder_log', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_tb_member_reminder_log AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_tb_member_reminder_log
(
     @CompanyID varchar(20)
    ,@Top       int = 200
)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TOP (@Top) r.ReminderId, r.SentOn, r.MemberId, m.MemberShipNo, m.MemberName, r.SentTo, r.DuesAmount, r.[Status], r.ErrorMessage
         , SentByUser = ISNULL(r.SentByUser, '')
         , PaidSince = CASE WHEN r.[Status] = 'Sent' THEN
                ISNULL((SELECT SUM(CONVERT(decimal(18,2), ISNULL(x.Credit, 0))) FROM dbo.tb_member_monthly_fee x
                        WHERE x.MemberID = r.MemberId AND x.SupportId = 21 AND x.TransType = 3
                          AND x.TransDate >= CONVERT(date, r.SentOn)), 0) ELSE 0 END
    FROM dbo.tb_member_reminder r
    LEFT JOIN dbo.tb_member_mst m ON m.memberId = r.MemberId
    WHERE r.CompanyId = @CompanyID
    ORDER BY r.ReminderId DESC;
END
GO

/* ---------------------------------------------------------------- menu entry: Setup -> Member -> Dues Reminders
   Given to the roles that have the Member Monthly Fee Slab page. The page itself also checks this entry. */
IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'MemberMonthlyFeeSlab.aspx')
    RAISERROR('MemberMonthlyFeeSlab.aspx not found in User_RoleAccessMaster - menu entry NOT added.', 16, 1)
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT 'Dues Reminders', 'DuesReminders.aspx', s.ForNew, s.ForUpdate, s.ForDelete, s.GroupName, ISNULL(s.Sort, 0) + 4, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = 'MemberMonthlyFeeSlab.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = 'DuesReminders.aspx' AND x.CompanyID = s.CompanyID);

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
    WHERE n.ForMenu = ''DuesReminders.aspx''
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql;
END
GO

-- check: the menu entry with its roles, then the members with dues
SELECT m.ForMenu, m.MenuName, m.GroupName, m.CompanyID, COUNT(d.RoleId) AS Roles
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu = 'DuesReminders.aspx'
GROUP BY m.ForMenu, m.MenuName, m.GroupName, m.CompanyID;

EXEC dbo.sp_tb_member_reminder_sel @CompanyID = '1';
GO

SET NOEXEC OFF;
GO
