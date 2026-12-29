/* ==========================================================================
   Email History (Setup -> Member -> Email History)
   Every email the website sends to a member (receipts, transaction received / approved, registration, password reset ...) is
   written here by clsSendImplicitSslEmail.SendEmail: when, what kind (Tag), to whom, subject, the body, sent or failed (and why),
   which user caused it and from which address, which member it is about.
   Run once on the website database (KSVJClone). Safe to run again.
   Adds: table tb_email_history, procedures tb_email_history_ins / _sel / _lists / _body, menu entry.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.tb_email_history', 'U') IS NULL
CREATE TABLE dbo.tb_email_history
(
     EmailId       int IDENTITY(1,1) NOT NULL CONSTRAINT PK_tb_email_history PRIMARY KEY
    ,SentOn        datetime       NOT NULL CONSTRAINT DF_tb_email_history_SentOn DEFAULT (GETDATE())
    ,CompanyId     varchar(20)    NULL
    ,Tag           varchar(60)    NOT NULL            -- what the email is: Donation Receipt, Transaction Received, Password Reset ...
    ,ToAddress     varchar(300)   NULL
    ,CcAddress     varchar(300)   NULL
    ,[Subject]     nvarchar(300)  NULL
    ,BodyHtml      nvarchar(max)  NULL
    ,[Status]      varchar(20)    NOT NULL            -- Sent / Failed / Test mode
    ,ErrorMessage  nvarchar(1000) NULL
    ,MemberId      int            NULL                -- the member the email is about (when known)
    ,SentByUser    varchar(100)   NULL                -- the logged-in user who caused it (blank: a visitor, e.g. registration / reset password)
    ,ClientIP      varchar(60)    NULL
    ,Attempts      int            NULL
    ,DurationMs    int            NULL
    ,HasAttachment bit            NOT NULL CONSTRAINT DF_tb_email_history_Att DEFAULT (0)
    ,MessageId     varchar(200)   NULL
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_tb_email_history_SentOn' AND object_id = OBJECT_ID('dbo.tb_email_history'))
    CREATE INDEX IX_tb_email_history_SentOn ON dbo.tb_email_history (SentOn DESC) INCLUDE (Tag, [Status], SentByUser, MemberId);
GO

IF OBJECT_ID('dbo.tb_email_history_ins', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.tb_email_history_ins AS RETURN 0');
GO
ALTER PROCEDURE dbo.tb_email_history_ins
(
     @CompanyId     varchar(20)    = NULL
    ,@Tag           varchar(60)
    ,@ToAddress     varchar(300)   = NULL
    ,@CcAddress     varchar(300)   = NULL
    ,@Subject       nvarchar(300)  = NULL
    ,@BodyHtml      nvarchar(max)  = NULL
    ,@Status        varchar(20)
    ,@ErrorMessage  nvarchar(1000) = NULL
    ,@MemberId      int            = NULL
    ,@SentByUser    varchar(100)   = NULL
    ,@ClientIP      varchar(60)    = NULL
    ,@Attempts      int            = NULL
    ,@DurationMs    int            = NULL
    ,@HasAttachment bit            = 0
    ,@MessageId     varchar(200)   = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.tb_email_history (CompanyId, Tag, ToAddress, CcAddress, [Subject], BodyHtml, [Status], ErrorMessage, MemberId,
                                      SentByUser, ClientIP, Attempts, DurationMs, HasAttachment, MessageId)
    VALUES (@CompanyId, @Tag, @ToAddress, @CcAddress, @Subject, @BodyHtml, @Status, @ErrorMessage, @MemberId,
            @SentByUser, @ClientIP, @Attempts, @DurationMs, @HasAttachment, @MessageId);
END
GO

IF OBJECT_ID('dbo.tb_email_history_sel', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.tb_email_history_sel AS RETURN 0');
GO
ALTER PROCEDURE dbo.tb_email_history_sel
(
     @CompanyId varchar(20)   = NULL
    ,@DateFrom  datetime      = NULL
    ,@DateTo    datetime      = NULL        -- the whole last day is included
    ,@Tag       varchar(60)   = NULL
    ,@Status    varchar(20)   = NULL
    ,@User      varchar(100)  = NULL        -- the user who caused the email
    ,@Search    nvarchar(200) = NULL        -- part of the address, subject, member name or membership no
    ,@Top       int           = 500
)
AS
BEGIN
    SET NOCOUNT ON;
    SET @Tag = NULLIF(@Tag, ''); SET @Status = NULLIF(@Status, ''); SET @User = NULLIF(@User, ''); SET @Search = NULLIF(LTRIM(RTRIM(@Search)), '');
    IF @DateTo IS NOT NULL SET @DateTo = DATEADD(DAY, 1, CONVERT(date, @DateTo));

    SELECT TOP (@Top)
           h.EmailId, h.SentOn, h.Tag, h.ToAddress, h.CcAddress, h.[Subject], h.[Status], h.ErrorMessage
         , h.MemberId, MemberName = ISNULL(m.MemberName, ''), MemberShipNo = ISNULL(m.MemberShipNo, '')
         , SentByUser = ISNULL(NULLIF(h.SentByUser, ''), '(visitor / system)')
         , h.ClientIP, h.Attempts, h.DurationMs, h.HasAttachment
    FROM dbo.tb_email_history h
    LEFT JOIN dbo.tb_member_mst m ON m.memberId = h.MemberId
    WHERE (@CompanyId IS NULL OR h.CompanyId IS NULL OR h.CompanyId = @CompanyId)
      AND (@DateFrom IS NULL OR h.SentOn >= @DateFrom)
      AND (@DateTo   IS NULL OR h.SentOn <  @DateTo)
      AND (@Tag    IS NULL OR h.Tag = @Tag)
      AND (@Status IS NULL OR h.[Status] = @Status)
      AND (@User   IS NULL OR ISNULL(NULLIF(h.SentByUser, ''), '(visitor / system)') = @User)
      AND (@Search IS NULL OR h.ToAddress LIKE '%' + @Search + '%' OR h.[Subject] LIKE '%' + @Search + '%'
                           OR m.MemberName LIKE '%' + @Search + '%' OR m.MemberShipNo LIKE '%' + @Search + '%')
    ORDER BY h.SentOn DESC, h.EmailId DESC;
END
GO

IF OBJECT_ID('dbo.tb_email_history_lists', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.tb_email_history_lists AS RETURN 0');
GO
ALTER PROCEDURE dbo.tb_email_history_lists
(
     @CompanyId varchar(20) = NULL
    ,@DateFrom  datetime    = NULL
    ,@DateTo    datetime    = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    IF @DateTo IS NOT NULL SET @DateTo = DATEADD(DAY, 1, CONVERT(date, @DateTo));

    -- 1: tags with the number of emails in the period
    SELECT Tag, Emails = COUNT(*), Failed = SUM(CASE WHEN [Status] = 'Failed' THEN 1 ELSE 0 END)
    FROM dbo.tb_email_history
    WHERE (@CompanyId IS NULL OR CompanyId IS NULL OR CompanyId = @CompanyId)
      AND (@DateFrom IS NULL OR SentOn >= @DateFrom) AND (@DateTo IS NULL OR SentOn < @DateTo)
    GROUP BY Tag ORDER BY Tag;

    -- 2: users (who caused the emails)
    SELECT UserName = ISNULL(NULLIF(SentByUser, ''), '(visitor / system)'), Emails = COUNT(*)
    FROM dbo.tb_email_history
    WHERE (@CompanyId IS NULL OR CompanyId IS NULL OR CompanyId = @CompanyId)
      AND (@DateFrom IS NULL OR SentOn >= @DateFrom) AND (@DateTo IS NULL OR SentOn < @DateTo)
    GROUP BY ISNULL(NULLIF(SentByUser, ''), '(visitor / system)') ORDER BY 1;
END
GO

IF OBJECT_ID('dbo.tb_email_history_body', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.tb_email_history_body AS RETURN 0');
GO
ALTER PROCEDURE dbo.tb_email_history_body
(
     @EmailId int
)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT EmailId, SentOn, Tag, ToAddress, CcAddress, [Subject], BodyHtml, [Status], ErrorMessage
    FROM dbo.tb_email_history WHERE EmailId = @EmailId;
END
GO

/* ---------------------------------------------------------------- menu entry: Setup -> Member -> Email History */
IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'MemberMonthlyFeeSlab.aspx')
    RAISERROR('MemberMonthlyFeeSlab.aspx not found in User_RoleAccessMaster - menu entry NOT added.', 16, 1)
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT 'Email History', 'EmailHistory.aspx', s.ForNew, s.ForUpdate, s.ForDelete, s.GroupName, ISNULL(s.Sort, 0) + 2, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = 'MemberMonthlyFeeSlab.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = 'EmailHistory.aspx' AND x.CompanyID = s.CompanyID);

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
    WHERE n.ForMenu = ''EmailHistory.aspx''
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql;
END
GO

-- check
SELECT m.ForMenu, m.MenuName, m.GroupName, m.CompanyID, COUNT(d.RoleId) AS Roles
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu = 'EmailHistory.aspx'
GROUP BY m.ForMenu, m.MenuName, m.GroupName, m.CompanyID;
GO

SET NOEXEC OFF;
GO
