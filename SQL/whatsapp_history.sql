/* ==========================================================================
   WhatsApp History (Setup -> Member -> WhatsApp History)
   Every message sent through clsWhatsApp (WhatsApp Business Cloud API) is written here: when, kind (Tag), phone, text or template,
   Sent / Failed / Test mode (and why), the id WhatsApp gave, the user who caused it and the member it is about.
   Run once on the website database (KSVJClone). Safe to run again.
   Adds: table tb_whatsapp_history, procedures tb_whatsapp_history_ins / _sel / _lists, menu entry.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.tb_whatsapp_history', 'U') IS NULL
CREATE TABLE dbo.tb_whatsapp_history
(
     WaId          int IDENTITY(1,1) NOT NULL CONSTRAINT PK_tb_whatsapp_history PRIMARY KEY
    ,SentOn        datetime       NOT NULL CONSTRAINT DF_tb_whatsapp_history_SentOn DEFAULT (GETDATE())
    ,CompanyId     varchar(20)    NULL
    ,Tag           varchar(60)    NOT NULL
    ,ToPhone       varchar(40)    NULL               -- digits with country code (923331234567)
    ,MessageType   varchar(20)    NULL               -- text / template
    ,TemplateName  varchar(120)   NULL
    ,BodyText      nvarchar(max)  NULL               -- the text, or the template parameters
    ,[Status]      varchar(20)    NOT NULL           -- Sent / Failed / Test mode
    ,ErrorMessage  nvarchar(1000) NULL
    ,ApiMessageId  varchar(200)   NULL               -- wamid... given by WhatsApp
    ,MemberId      int            NULL
    ,SentByUser    varchar(100)   NULL
    ,ClientIP      varchar(60)    NULL
    ,HttpStatus    int            NULL
    ,DurationMs    int            NULL
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_tb_whatsapp_history_SentOn' AND object_id = OBJECT_ID('dbo.tb_whatsapp_history'))
    CREATE INDEX IX_tb_whatsapp_history_SentOn ON dbo.tb_whatsapp_history (SentOn DESC) INCLUDE (Tag, [Status], SentByUser, MemberId);
GO

IF OBJECT_ID('dbo.tb_whatsapp_history_ins', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.tb_whatsapp_history_ins AS RETURN 0');
GO
ALTER PROCEDURE dbo.tb_whatsapp_history_ins
(
     @CompanyId     varchar(20)    = NULL
    ,@Tag           varchar(60)
    ,@ToPhone       varchar(40)    = NULL
    ,@MessageType   varchar(20)    = NULL
    ,@TemplateName  varchar(120)   = NULL
    ,@BodyText      nvarchar(max)  = NULL
    ,@Status        varchar(20)
    ,@ErrorMessage  nvarchar(1000) = NULL
    ,@ApiMessageId  varchar(200)   = NULL
    ,@MemberId      int            = NULL
    ,@SentByUser    varchar(100)   = NULL
    ,@ClientIP      varchar(60)    = NULL
    ,@HttpStatus    int            = NULL
    ,@DurationMs    int            = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.tb_whatsapp_history (CompanyId, Tag, ToPhone, MessageType, TemplateName, BodyText, [Status], ErrorMessage, ApiMessageId,
                                         MemberId, SentByUser, ClientIP, HttpStatus, DurationMs)
    VALUES (@CompanyId, @Tag, @ToPhone, @MessageType, @TemplateName, @BodyText, @Status, @ErrorMessage, @ApiMessageId,
            @MemberId, @SentByUser, @ClientIP, @HttpStatus, @DurationMs);
END
GO

IF OBJECT_ID('dbo.tb_whatsapp_history_sel', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.tb_whatsapp_history_sel AS RETURN 0');
GO
ALTER PROCEDURE dbo.tb_whatsapp_history_sel
(
     @CompanyId varchar(20)   = NULL
    ,@DateFrom  datetime      = NULL
    ,@DateTo    datetime      = NULL        -- the whole last day is included
    ,@Tag       varchar(60)   = NULL
    ,@Status    varchar(20)   = NULL
    ,@User      varchar(100)  = NULL
    ,@Search    nvarchar(200) = NULL        -- part of the phone, text, template name, member name or membership no
    ,@Top       int           = 500
)
AS
BEGIN
    SET NOCOUNT ON;
    SET @Tag = NULLIF(@Tag, ''); SET @Status = NULLIF(@Status, ''); SET @User = NULLIF(@User, ''); SET @Search = NULLIF(LTRIM(RTRIM(@Search)), '');
    IF @DateTo IS NOT NULL SET @DateTo = DATEADD(DAY, 1, CONVERT(date, @DateTo));

    SELECT TOP (@Top)
           h.WaId, h.SentOn, h.Tag, h.ToPhone, h.MessageType, h.TemplateName, h.BodyText, h.[Status], h.ErrorMessage, h.ApiMessageId
         , h.MemberId, MemberName = ISNULL(m.MemberName, ''), MemberShipNo = ISNULL(m.MemberShipNo, '')
         , SentByUser = ISNULL(NULLIF(h.SentByUser, ''), '(visitor / system)')
         , h.HttpStatus, h.DurationMs
    FROM dbo.tb_whatsapp_history h
    LEFT JOIN dbo.tb_member_mst m ON m.memberId = h.MemberId
    WHERE (@CompanyId IS NULL OR h.CompanyId IS NULL OR h.CompanyId = @CompanyId)
      AND (@DateFrom IS NULL OR h.SentOn >= @DateFrom)
      AND (@DateTo   IS NULL OR h.SentOn <  @DateTo)
      AND (@Tag    IS NULL OR h.Tag = @Tag)
      AND (@Status IS NULL OR h.[Status] = @Status)
      AND (@User   IS NULL OR ISNULL(NULLIF(h.SentByUser, ''), '(visitor / system)') = @User)
      AND (@Search IS NULL OR h.ToPhone LIKE '%' + @Search + '%' OR h.BodyText LIKE '%' + @Search + '%' OR h.TemplateName LIKE '%' + @Search + '%'
                           OR m.MemberName LIKE '%' + @Search + '%' OR m.MemberShipNo LIKE '%' + @Search + '%')
    ORDER BY h.SentOn DESC, h.WaId DESC;
END
GO

IF OBJECT_ID('dbo.tb_whatsapp_history_lists', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.tb_whatsapp_history_lists AS RETURN 0');
GO
ALTER PROCEDURE dbo.tb_whatsapp_history_lists
(
     @CompanyId varchar(20) = NULL
    ,@DateFrom  datetime    = NULL
    ,@DateTo    datetime    = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    IF @DateTo IS NOT NULL SET @DateTo = DATEADD(DAY, 1, CONVERT(date, @DateTo));

    SELECT Tag, Messages = COUNT(*), Failed = SUM(CASE WHEN [Status] = 'Failed' THEN 1 ELSE 0 END)
    FROM dbo.tb_whatsapp_history
    WHERE (@CompanyId IS NULL OR CompanyId IS NULL OR CompanyId = @CompanyId)
      AND (@DateFrom IS NULL OR SentOn >= @DateFrom) AND (@DateTo IS NULL OR SentOn < @DateTo)
    GROUP BY Tag ORDER BY Tag;

    SELECT UserName = ISNULL(NULLIF(SentByUser, ''), '(visitor / system)'), Messages = COUNT(*)
    FROM dbo.tb_whatsapp_history
    WHERE (@CompanyId IS NULL OR CompanyId IS NULL OR CompanyId = @CompanyId)
      AND (@DateFrom IS NULL OR SentOn >= @DateFrom) AND (@DateTo IS NULL OR SentOn < @DateTo)
    GROUP BY ISNULL(NULLIF(SentByUser, ''), '(visitor / system)') ORDER BY 1;
END
GO

/* ---------------------------------------------------------------- menu entry: Setup -> Member -> WhatsApp History */
IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'MemberMonthlyFeeSlab.aspx')
    RAISERROR('MemberMonthlyFeeSlab.aspx not found in User_RoleAccessMaster - menu entry NOT added.', 16, 1)
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT 'WhatsApp History', 'WhatsAppHistory.aspx', s.ForNew, s.ForUpdate, s.ForDelete, s.GroupName, ISNULL(s.Sort, 0) + 3, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = 'MemberMonthlyFeeSlab.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = 'WhatsAppHistory.aspx' AND x.CompanyID = s.CompanyID);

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
    WHERE n.ForMenu = ''WhatsAppHistory.aspx''
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql;
END
GO

-- check
SELECT m.ForMenu, m.MenuName, m.GroupName, m.CompanyID, COUNT(d.RoleId) AS Roles
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu = 'WhatsAppHistory.aspx'
GROUP BY m.ForMenu, m.MenuName, m.GroupName, m.CompanyID;
GO

SET NOEXEC OFF;
GO
