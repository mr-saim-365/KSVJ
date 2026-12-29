/* ==========================================================================
   Events and member attendance (phase 1: QR / CNIC / manual; thumb scanner is added later)
   Run once on each database (local and server). Safe to run again.
   1. tb_event             - an event (general meeting, Eid gathering ...)
   2. tb_event_attendance  - one row per member per event (Method: QR, Manual, later Thumb)
   3. menu entry "Events & Attendance" (copies the Member List roles)
   ========================================================================== */

IF OBJECT_ID('dbo.tb_event') IS NULL
CREATE TABLE dbo.tb_event
(
    EventId     int IDENTITY(1,1) NOT NULL CONSTRAINT PK_tb_event PRIMARY KEY,
    CompanyID   varchar(10)   NOT NULL,
    EventTitle  nvarchar(150) NOT NULL,
    EventType   nvarchar(50)  NULL,
    EventDate   date          NOT NULL,
    Venue       nvarchar(150) NULL,
    Notes       nvarchar(500) NULL,
    IsClosed    bit           NOT NULL CONSTRAINT DF_tb_event_IsClosed DEFAULT (0),
    Del         bit           NOT NULL CONSTRAINT DF_tb_event_Del DEFAULT (0),
    CreatedBy   varchar(50)   NULL,
    CreatedOn   datetime      NOT NULL CONSTRAINT DF_tb_event_CreatedOn DEFAULT (GETDATE())
);
GO

IF OBJECT_ID('dbo.tb_event_attendance') IS NULL
CREATE TABLE dbo.tb_event_attendance
(
    AttendanceId int IDENTITY(1,1) NOT NULL CONSTRAINT PK_tb_event_attendance PRIMARY KEY,
    EventId      int          NOT NULL CONSTRAINT FK_tb_event_attendance_event REFERENCES dbo.tb_event (EventId),
    MemberId     int          NOT NULL,
    MarkedOn     datetime     NOT NULL CONSTRAINT DF_tb_event_attendance_MarkedOn DEFAULT (GETDATE()),
    Method       varchar(10)  NOT NULL,          -- QR, Manual, Thumb
    MarkedBy     varchar(50)  NULL,
    CONSTRAINT UQ_tb_event_attendance UNIQUE (EventId, MemberId)   -- a member is present once per event
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_tb_event_attendance_Member' AND object_id = OBJECT_ID('dbo.tb_event_attendance'))
    CREATE INDEX IX_tb_event_attendance_Member ON dbo.tb_event_attendance (MemberId, EventId);
GO

/* ---- menu entry (same group, companies and roles as Member List) ---- */
IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'MemberList.aspx')
    RAISERROR('MemberList.aspx not found in User_RoleAccessMaster - menu entry NOT added.', 16, 1)
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT 'Events & Attendance', 'Events.aspx', '', '', '', s.GroupName, ISNULL(s.Sort, 0) + 2, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = 'MemberList.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x
                      WHERE x.ForMenu = 'Events.aspx' AND x.CompanyID = s.CompanyID);

    -- copy every column of the Member List role rows (the detail table has more columns on some databases,
    -- e.g. LastUpdateBy NOT NULL); only the menu id changes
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
    JOIN dbo.User_RoleAccessMaster s ON s.ForMenu = ''MemberList.aspx'' AND s.CompanyID = n.CompanyID
    JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = s.RoleAccessMasterId
    WHERE n.ForMenu = ''Events.aspx''
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql;
END
GO

-- check
SELECT m.RoleAccessMasterId, m.MenuName, m.ForMenu, m.GroupName, m.CompanyID, d.RoleId
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu IN ('MemberList.aspx', 'Events.aspx')
ORDER BY m.CompanyID, m.ForMenu, d.RoleId;
GO
