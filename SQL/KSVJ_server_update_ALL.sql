/* ==========================================================================
   KSVJ - ALL database changes for the server (everything except the accounts transfer)
   Run in SSMS on the website's database (select it in the toolbar first). BACK UP FIRST.
   Safe to run again: every part checks before it changes anything.

   Parts, in order:
     1  server_changes.sql          newsletter description + procedure, emergency contact columns, "Member ID Card" menu
     2  fix_member_account_roles    member login accounts with the missing role 55 -> 15
     3  event_attendance.sql        events + attendance tables, "Events & Attendance" menu
     4  passkey_login.sql           fingerprint login table
     5  monthly_fee_auto.sql        monthly fee procedures (Member type only, automatic charge procedure)
     6  monthly_fee_catchup.sql     fee slab 2026 (75), Month_Detail auto-add of a new month, automatic catch-up of every missing month, fee generation log table
     7  ask_ai.sql                  "Ask Your Data" (AI) tables, views, procedures and menu entry
     8  month_update_page.sql       Setup -> Member -> Month Update page: procedure + menu entry
     9  member_donation_history_menu.sql   Member menu entry "Member Donation History" (after Member List)
    10  member_search_type.sql      Member List search also finds the member type (Overseas, DOJ ...)
    11  member_fee_generate_from.sql   fee of one member from a chosen month (Donation History -> Generate Fee)
    12  member_cnic_unique.sql      one CNIC = one membership; Delete only tags the member
    13  member_cnic_requests.sql    registration / update information: one CNIC = one membership
    14  email_history.sql           Email History: table, procedures, menu entry (Setup -> Member)
    15  whatsapp_history.sql        WhatsApp History: table, procedures, menu entry (Setup -> Member)
    16  receipt_ledger_posting.sql  Save & Lock of a receipt posts to the ledger (Account_Transaction) with member / nature tag; old receipts tagged and posted
    17  member_ledger_status.sql    Member Ledger: voucher / posted-to-ledger status procedure
    18  dashboard_donations.sql     Dashboard donation insights procedure (KPIs, charts, top donors, dues)
    19  group_ledger.sql            Group Ledger: account-list procedure + menu entry (Accounts -> Group Ledger)
    20  dashboard_members.sql       Dashboard member insights procedure (Member / DOJ / Overseas, members added per month)
    21  member_backup.sql           Members List Detail -> Backup (all data): procedure (members, wives, children, education, profession, living history, documents, donation history)
    22  election_voting.sql         Election Voting (counter page), Election Result and Election Voter Setup (who may vote): procedures, rule table, one-vote index, menu entries
    23  donation_pivot.sql          Donation Pivot (Accounts menu): donations by nature of payment and month - procedure + menu entry
    24  voucher_post_balance.sql    Vouchers: last check in Account_Voucher_Post - a voucher is never posted when debit and credit are not equal
    25  loan_register.sql           Loan Register + Loan Reports: new loan columns (category, staff, borrower, guarantors ...), loan procedures, 2 menu entries
    26  loan_import_excel.sql       Loan.xlsx import (ONCE): backs up and REPLACES all loans and loan payments with the 42 loans of Loan.xlsx
    27  db_maintenance.sql          Database Maintenance page (Configuration): run log + table size tables, health check / statistics / index / disk procedures, menu entry
    28  voucher_double_post.sql     Double Posted Vouchers page (Accounts): PV / RV / JV posted to the ledger more than once - list, preview, fix procedures, backup table, menu entry

   NOT in this file (run later, on purpose):
     - monthly_fee_auto.sql step 4 (SQL Agent job; not needed: the website runs the monthly fee itself)
     - password_hashing_prepare.sql (only when password hashing is switched on)
     - the accounts transfer (migration folder)
   ========================================================================== */
IF DB_NAME() IN ('master', 'model', 'msdb', 'tempdb') OR DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Select the KSVJClone website database (not the old KSVJ) in the toolbar first, then run again.', 16, 1);
    SET NOEXEC ON;     -- nothing below runs (it is switched off again at the end)
END
GO
PRINT 'Running in database: ' + DB_NAME();
GO
/* ################################################################
   PART: 1 newsletter, emergency contact, ID card menu   (source file: server_changes.sql)
   ################################################################ */
/* ==========================================================================
   KSVJ - database changes for the server (run in this order, once)
   Run the whole file in SQL Server Management Studio on the database the
   website uses (select the database in the toolbar first). Safe to run again.

   1. tb_NewsLetter.Description  -> nvarchar(max)   (long newsletter text)
   2. sp_tb_NewsLetter_ins       -> @Description nvarchar(max)
   3. tb_member_mst.EmergencyContactNo column       (ID card emergency number)
      tb_member_mst_temp.EmergencyContactNo           (same, for registrations / update requests)

   4. "Member ID Card" menu entry in User_RoleAccessMaster / User_RoleAccessDetail
      (copied from the Member List entry, same roles and access)
   ========================================================================== */


/* ---- 1. Newsletter description column ---- */
IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
           WHERE TABLE_NAME = 'tb_NewsLetter' AND COLUMN_NAME = 'Description'
             AND CHARACTER_MAXIMUM_LENGTH <> -1)
    ALTER TABLE dbo.tb_NewsLetter ALTER COLUMN [Description] nvarchar(max) NULL;
GO


/* ---- 2. Newsletter insert procedure ---- */
ALTER PROCEDURE [dbo].[sp_tb_NewsLetter_ins]
(
     @Id                  int = NULL
    ,@MemberId            int = NULL
    ,@CompanyID           varchar(100) = NULL
    ,@TransDate           datetime = NULL
    ,@UploadDate          datetime = NULL
    ,@ExecutionDate       datetime = NULL
    ,@DocTitle            varchar(500) = NULL
    ,@DocPath             nvarchar(400) = NULL
    ,@FileExtenstion      varchar(50) = NULL
    ,@IsBulletNews        varchar(100) = NULL
    ,@Description         nvarchar(max) = NULL      -- was nvarchar(500)
    ,@PicturePath         nvarchar(400) = NULL
)
AS
BEGIN

    SET NOCOUNT ON;

    DECLARE
         @errornumber int
        ,@errormessage varchar(255)
        ,@dbaction varchar(255)
        ,@rtn int
        ,@NewId int;


    SET @dbaction = 'insert';


    EXEC @rtn = sp_tb_NewsLetter_chk
          @dbaction = @dbaction
        , @Id = @Id;


    IF @rtn != 0
    BEGIN
        RETURN @rtn;
    END;


    BEGIN TRAN;


    INSERT INTO tb_NewsLetter
    (
          CompanyID
        , TransDate
        , UploadDate
        , ExecutionDate
        , DocTitle
        , DocPath
        , FileExtenstion
        , IsBulletNews
        , Description
        , PicturePath
    )
    VALUES
    (
          @CompanyID
        , @TransDate
        , @UploadDate
        , @ExecutionDate
        , @DocTitle
        , @DocPath
        , @FileExtenstion
        , @IsBulletNews
        , @Description
        , @PicturePath
    );


    IF @@ERROR != 0
    BEGIN
        ROLLBACK TRAN;

        THROW 99999,
              'An error has occurred inserting data into the table',
              1;

        RETURN 99999;
    END;


    SET @NewId = CONVERT(int, SCOPE_IDENTITY());


    COMMIT TRAN;


    -- Return generated newsletter ID
    SELECT @NewId AS Id;


    RETURN 0;

END
GO


/* ---- 3. Member emergency contact column ---- */
IF COL_LENGTH('dbo.tb_member_mst', 'EmergencyContactNo') IS NULL
    ALTER TABLE dbo.tb_member_mst ADD EmergencyContactNo varchar(30) NULL;
GO


/* ---- 3b. Same column on the pending registration / update-request table ---- */
IF COL_LENGTH('dbo.tb_member_mst_temp', 'EmergencyContactNo') IS NULL
    ALTER TABLE dbo.tb_member_mst_temp ADD EmergencyContactNo varchar(30) NULL;
GO


/* ---- 4. "Member ID Card" menu entry (role access) ----
   Copies the Member List menu entry: same group, same companies, and the same
   roles with the same access flags. So everyone who sees Member List (staff and
   the member role) also sees ID Card; change per role later on the Role Access
   screen if needed. Safe to run again (it never inserts twice). */
IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'MemberList.aspx')
    RAISERROR('MemberList.aspx not found in User_RoleAccessMaster - menu entry NOT added.', 16, 1)
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT 'Member ID Card', 'MemberIdCard.aspx', '', '', '', s.GroupName, ISNULL(s.Sort, 0) + 1, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = 'MemberList.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x
                      WHERE x.ForMenu = 'MemberIdCard.aspx' AND x.CompanyID = s.CompanyID);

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
    WHERE n.ForMenu = ''MemberIdCard.aspx''
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql;
END
GO

-- check: the new menu entry and the roles that got it
SELECT m.RoleAccessMasterId, m.MenuName, m.ForMenu, m.GroupName, m.Sort, m.CompanyID,
       d.RoleId, d.IsNew, d.IsUpdate, d.IsDelete
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu IN ('MemberList.aspx', 'MemberIdCard.aspx')
ORDER BY m.CompanyID, m.ForMenu, d.RoleId;
GO


/* ---- check (optional) ---- */
SELECT TABLE_NAME, COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH
FROM INFORMATION_SCHEMA.COLUMNS
WHERE (TABLE_NAME = 'tb_NewsLetter' AND COLUMN_NAME = 'Description')
   OR (TABLE_NAME IN ('tb_member_mst', 'tb_member_mst_temp') AND COLUMN_NAME = 'EmergencyContactNo');
-- expected: Description = -1 (max), EmergencyContactNo = 30 (two rows: tb_member_mst and tb_member_mst_temp)
GO
GO

/* ################################################################
   PART: 2 member account roles   (source file: fix_member_account_roles.sql)
   ################################################################ */
/* Member login accounts created with RoleId 55, a role that does not exist in
   User_RoleType for company 1 (only 1, 2 and 15 exist). The login procedure
   User_mst_CheckLogin joins User_RoleType, so these accounts always got
   "Invalid CNIC or password", even with the right password.

   Fix: give them the member role (15). Found 2026-10-04: 93 accounts (UserId 167 to 259)
   plus UserId 159 (Azmeer, fixed separately).
   Take a backup first. Run on every database that has these accounts (local and server). */

-- 1) preview
SELECT COUNT(*) AS AccountsToFix
FROM dbo.User_mst
WHERE RoleId = 55 AND CompanyId = 1 AND CNICNo IS NOT NULL;

-- 2) fix
BEGIN TRAN;

UPDATE dbo.User_mst
SET RoleId = 15
WHERE RoleId = 55 AND CompanyId = 1 AND CNICNo IS NOT NULL;

SELECT @@ROWCOUNT AS Updated;   -- should equal AccountsToFix

-- number right?  COMMIT TRAN;   otherwise  ROLLBACK TRAN;
COMMIT TRAN;

-- 3) any account still without a matching role?
SELECT u.UserId, u.UserName, u.CNICNo, u.RoleId, u.CompanyId
FROM dbo.User_mst u
LEFT JOIN dbo.User_RoleType ut ON ut.RoleId = u.RoleId AND ut.CompanyID = u.CompanyId
WHERE ut.RoleId IS NULL;
-- expected: only UserId 3 (KSVJ, role 25) is left. Decide separately what role 25 should be.
GO

/* ################################################################
   PART: 3 events and attendance   (source file: event_attendance.sql)
   ################################################################ */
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
GO

/* ################################################################
   PART: 4 fingerprint login   (source file: passkey_login.sql)
   ################################################################ */
/* ==========================================================================
   Passkey (fingerprint / face / screen lock) login
   Only the PUBLIC key of the member's device is stored - never a fingerprint.
   Run once on each database (local and server). Safe to run again.
   ========================================================================== */

IF OBJECT_ID('dbo.tb_user_passkey') IS NULL
CREATE TABLE dbo.tb_user_passkey
(
    PasskeyId    int IDENTITY(1,1) NOT NULL CONSTRAINT PK_tb_user_passkey PRIMARY KEY,
    UserId       int            NOT NULL,                 -- User_mst.UserId
    CredentialId varchar(700)   NOT NULL,                 -- id of the passkey (base64url)
    PublicKey    varbinary(max) NOT NULL,                 -- COSE public key of the device
    Alg          int            NOT NULL,                 -- -7 = ES256, -257 = RS256
    SignCount    bigint         NOT NULL CONSTRAINT DF_tb_user_passkey_SignCount DEFAULT (0),
    DeviceName   nvarchar(100)  NULL,
    CreatedOn    datetime       NOT NULL CONSTRAINT DF_tb_user_passkey_CreatedOn DEFAULT (GETDATE()),
    LastUsedOn   datetime       NULL,
    Del          bit            NOT NULL CONSTRAINT DF_tb_user_passkey_Del DEFAULT (0)
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_tb_user_passkey_Credential' AND object_id = OBJECT_ID('dbo.tb_user_passkey'))
    CREATE UNIQUE INDEX UX_tb_user_passkey_Credential ON dbo.tb_user_passkey (CredentialId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_tb_user_passkey_User' AND object_id = OBJECT_ID('dbo.tb_user_passkey'))
    CREATE INDEX IX_tb_user_passkey_User ON dbo.tb_user_passkey (UserId, Del);
GO

-- check
SELECT COUNT(*) AS PasskeysSaved FROM dbo.tb_user_passkey;
GO
GO

/* ################################################################
   PART: 5 monthly fee procedures (steps 1-3 only)   (source file: monthly_fee_auto.sql)
   ################################################################ */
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
GO

SET NOEXEC OFF;
GO
PRINT 'KSVJ server update finished. Check the result sets above.';
GO

-- final check: the new objects
SELECT 'tb_event' AS Item, CASE WHEN OBJECT_ID('dbo.tb_event') IS NULL THEN 'MISSING' ELSE 'ok' END AS State
UNION ALL SELECT 'tb_event_attendance', CASE WHEN OBJECT_ID('dbo.tb_event_attendance') IS NULL THEN 'MISSING' ELSE 'ok' END
UNION ALL SELECT 'tb_user_passkey', CASE WHEN OBJECT_ID('dbo.tb_user_passkey') IS NULL THEN 'MISSING' ELSE 'ok' END
UNION ALL SELECT 'EmergencyContactNo (member)', CASE WHEN COL_LENGTH('dbo.tb_member_mst','EmergencyContactNo') IS NULL THEN 'MISSING' ELSE 'ok' END
UNION ALL SELECT 'sp_tb_member_fee_gen_auto', CASE WHEN OBJECT_ID('dbo.sp_tb_member_fee_gen_auto') IS NULL THEN 'MISSING' ELSE 'ok' END
UNION ALL SELECT 'menu: MemberIdCard.aspx (master rows)', CASE WHEN EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu='MemberIdCard.aspx') THEN 'ok' ELSE 'MISSING' END
UNION ALL SELECT 'menu: MemberIdCard.aspx (role rows)', CASE WHEN EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster m JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId WHERE m.ForMenu='MemberIdCard.aspx') THEN 'ok' ELSE 'MISSING' END
UNION ALL SELECT 'menu: Events.aspx (master rows)', CASE WHEN EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu='Events.aspx') THEN 'ok' ELSE 'MISSING' END
UNION ALL SELECT 'menu: Events.aspx (role rows)', CASE WHEN EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster m JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId WHERE m.ForMenu='Events.aspx') THEN 'ok' ELSE 'MISSING' END;
GO
/* ################################################################
   PART: 6 monthly fee slab 2026, Month_Detail auto-add, catch-up, generation log   (source file: monthly_fee_catchup.sql)
   ################################################################ */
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

/* ################################################################
   PART: 7 Ask Your Data (AI)   (source file: ask_ai.sql)
   ################################################################ */
/* ==========================================================================
   Ask Your Data (Accounts menu) - plain-language questions answered from the database.
   Run once on the website database (KSVJClone). Safe to run again.

   Adds
     tables      AI_Ask_Views (the views the assistant may read), AI_Ask_Log (audit log of every question)
     views       vAI_Members, vAI_MemberFees, vAI_Vouchers, vAI_AccountTransactions, vAI_ChartOfAccounts
                 (each shows only the rows of the company in SESSION_CONTEXT 'CompanyId', which the page sets
                  when it runs a question, so a user can never see another company)
     procedures  AI_Ask_Catalog, AI_Ask_Usage, AI_Ask_Log_Ins
     menu        Accounts -> Ask Your Data (AskData.aspx), for the staff roles that have the Member List menu

   Optional, recommended on the server: a login that can only SELECT the vAI_* views, put in Web.config as
   AskAI_ConnectionString (the page then runs the generated query with it). Example at the end of this file.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---------------------------------------------------------------- tables */
IF OBJECT_ID('dbo.AI_Ask_Views', 'U') IS NULL
CREATE TABLE dbo.AI_Ask_Views
(
     ViewName    varchar(100)  NOT NULL CONSTRAINT PK_AI_Ask_Views PRIMARY KEY
    ,Description nvarchar(1000) NOT NULL
    ,SortOrder   int           NOT NULL CONSTRAINT DF_AI_Ask_Views_Sort DEFAULT (0)
    ,IsActive    bit           NOT NULL CONSTRAINT DF_AI_Ask_Views_Active DEFAULT (1)
);
GO

IF OBJECT_ID('dbo.AI_Ask_Log', 'U') IS NULL
CREATE TABLE dbo.AI_Ask_Log
(
     LogId        int IDENTITY(1,1) NOT NULL CONSTRAINT PK_AI_Ask_Log PRIMARY KEY
    ,AskedOn      datetime      NOT NULL CONSTRAINT DF_AI_Ask_Log_On DEFAULT (GETDATE())
    ,CompanyId    int           NULL
    ,UserName     varchar(100)  NOT NULL
    ,Question     nvarchar(1000) NULL
    ,GeneratedSql nvarchar(max) NULL
    ,RowsReturned int           NULL
    ,Ms           int           NULL
    ,InputTokens  int           NULL
    ,OutputTokens int           NULL
    ,Status       varchar(20)   NOT NULL      -- ok / error / blocked / refused / limit / summary
    ,Error        nvarchar(500) NULL
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_AI_Ask_Log_User' AND object_id = OBJECT_ID('dbo.AI_Ask_Log'))
    CREATE INDEX IX_AI_Ask_Log_User ON dbo.AI_Ask_Log (UserName, AskedOn);
GO

/* ---------------------------------------------------------------- views (company filter: the session value set by the page) */
IF OBJECT_ID('dbo.vAI_Members', 'V') IS NOT NULL DROP VIEW dbo.vAI_Members;
GO
CREATE VIEW dbo.vAI_Members
AS
SELECT  m.memberId
      , m.MemberShipNo
      , m.MemberName
      , m.MemberFatherName
      , m.Gender
      , m.CellNo
      , m.CNICNo
      , m.Territory
      , m.PostalAddress
      , m.Status
      , m.DughterOfJamat
      , m.Remarks
FROM dbo.tb_member_mst m
WHERE CONVERT(varchar(20), m.CompanyID) = CONVERT(varchar(20), SESSION_CONTEXT(N'CompanyId'));
GO

IF OBJECT_ID('dbo.vAI_MemberFees', 'V') IS NOT NULL DROP VIEW dbo.vAI_MemberFees;
GO
CREATE VIEW dbo.vAI_MemberFees
AS
SELECT  f.MemberID
      , m.MemberShipNo
      , m.MemberName
      , f.TransDate
      , Charged = CONVERT(decimal(18, 2), ISNULL(f.Debit, 0))
      , Paid    = CONVERT(decimal(18, 2), ISNULL(f.Credit, 0))
      , f.TransType
      , f.SupportId
FROM dbo.tb_member_monthly_fee f
JOIN dbo.tb_member_mst m ON m.memberId = f.MemberID
WHERE CONVERT(varchar(20), m.CompanyID) = CONVERT(varchar(20), SESSION_CONTEXT(N'CompanyId'));
GO

IF OBJECT_ID('dbo.vAI_Vouchers', 'V') IS NOT NULL DROP VIEW dbo.vAI_Vouchers;
GO
CREATE VIEW dbo.vAI_Vouchers
AS
SELECT  v.VoucherId
      , v.VoucherType
      , v.VoucherDate
      , v.Narration
      , v.ChequeNo
      , IsPosted = ISNULL(v.IsPost, 0)
      , Debit    = ISNULL(t.Debit, 0)
      , Credit   = ISNULL(t.Credit, 0)
FROM dbo.Account_VoucherEMaster v
OUTER APPLY (SELECT Debit = SUM(d.Debit), Credit = SUM(d.Credit)
             FROM dbo.Account_VoucherEDetail d WHERE d.VoucherId = v.VoucherId) t
WHERE CONVERT(varchar(20), v.CompanyId) = CONVERT(varchar(20), SESSION_CONTEXT(N'CompanyId'));
GO

IF OBJECT_ID('dbo.vAI_ChartOfAccounts', 'V') IS NOT NULL DROP VIEW dbo.vAI_ChartOfAccounts;
GO
CREATE VIEW dbo.vAI_ChartOfAccounts
AS
SELECT  a.AccountID
      , a.AccountTitle
      , ParentAccountID = a.IsChildOf
      , AccountLevel    = a.TotLevel
      , IsHeadAccount   = a.IsHeadAccount
      , Nature          = CASE a.nature WHEN 'A' THEN 'Asset' WHEN 'L' THEN 'Liability' WHEN 'E' THEN 'Expense'
                                        WHEN 'R' THEN 'Revenue' WHEN 'C' THEN 'Capital' ELSE ISNULL(a.nature, '') END
      , a.IsActive
FROM dbo.Account_Master1 a
WHERE CONVERT(varchar(20), a.CompanyID) = CONVERT(varchar(20), SESSION_CONTEXT(N'CompanyId'));
GO

IF OBJECT_ID('dbo.vAI_AccountTransactions', 'V') IS NOT NULL DROP VIEW dbo.vAI_AccountTransactions;
GO
CREATE VIEW dbo.vAI_AccountTransactions
AS
SELECT  t.TransactionDate
      , t.VoucherId
      , AccountID    = t.AccountIDNew
      , a.AccountTitle
      , Debit        = ISNULL(t.Debit, 0)
      , Credit       = ISNULL(t.Credit, 0)
FROM dbo.Account_Transaction t
LEFT JOIN dbo.Account_Master1 a ON a.CompanyID = t.CompanyId AND a.AccountID = t.AccountIDNew
WHERE CONVERT(varchar(20), t.CompanyId) = CONVERT(varchar(20), SESSION_CONTEXT(N'CompanyId'));
GO

/* ---------------------------------------------------------------- what the assistant is told about each view */
DELETE FROM dbo.AI_Ask_Views;
INSERT INTO dbo.AI_Ask_Views (ViewName, Description, SortOrder) VALUES
 ('vAI_Members',
  N'One row per member of the jamat. Status = ''0'' means an active member; DughterOfJamat = ''0'' means a normal member (monthly fee is charged only to Status 0 and DughterOfJamat 0). CellNo is the mobile number, MemberShipNo the membership number.', 1)
,('vAI_MemberFees',
  N'Monthly member fee ledger, one row per charge or receipt. Charged = fee charged to the member, Paid = amount received. TransType ''3'' with SupportId ''21'' is the ordinary monthly fee. Outstanding dues of a member = SUM(Charged) - SUM(Paid).', 2)
,('vAI_Vouchers',
  N'Accounting vouchers, one row per voucher. VoucherType: PV = payment, RV = receipt, JV = journal. Debit and Credit are the voucher totals. IsPosted = 1 when posted to the ledger.', 3)
,('vAI_AccountTransactions',
  N'Ledger lines (posted voucher lines), one row per account per voucher. Use for expense, income and balance questions by account and date. Account ids starting 1 are assets, 2 liabilities, 3 capital, 4 revenue, 5 expenses.', 4)
,('vAI_ChartOfAccounts',
  N'Chart of accounts. IsHeadAccount = ''Y'' for group accounts, ''N'' for accounts that receive transactions. Join vAI_AccountTransactions.AccountID = vAI_ChartOfAccounts.AccountID for the account details.', 5);
GO

/* ---------------------------------------------------------------- procedures */
IF OBJECT_ID('dbo.AI_Ask_Catalog', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.AI_Ask_Catalog AS RETURN 0');
GO
ALTER PROCEDURE dbo.AI_Ask_Catalog
AS
BEGIN
    SET NOCOUNT ON;
    -- the active views with their columns (what the assistant may use)
    SELECT  v.ViewName, v.Description, ColName = c.name, TypeName = t.name
    FROM    dbo.AI_Ask_Views v
    JOIN    sys.columns c ON c.object_id = OBJECT_ID('dbo.' + v.ViewName)
    JOIN    sys.types t   ON t.user_type_id = c.user_type_id
    WHERE   v.IsActive = 1
    ORDER BY v.SortOrder, v.ViewName, c.column_id;
END
GO

IF OBJECT_ID('dbo.AI_Ask_Usage', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.AI_Ask_Usage AS RETURN 0');
GO
ALTER PROCEDURE dbo.AI_Ask_Usage
(
     @UserName varchar(100)
)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT  QuestionsToday = (SELECT COUNT(*) FROM dbo.AI_Ask_Log
                              WHERE UserName = @UserName AND AskedOn >= CONVERT(date, GETDATE()) AND Status <> 'limit')
           ,CallsThisMonth = (SELECT COUNT(*) FROM dbo.AI_Ask_Log
                              WHERE AskedOn >= DATEADD(DAY, 1 - DAY(GETDATE()), CONVERT(date, GETDATE()))
                                AND Status IN ('ok', 'refused', 'blocked', 'summary'));
END
GO

IF OBJECT_ID('dbo.AI_Ask_Log_Ins', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.AI_Ask_Log_Ins AS RETURN 0');
GO
ALTER PROCEDURE dbo.AI_Ask_Log_Ins
(
     @CompanyId    int           = NULL
    ,@UserName     varchar(100)
    ,@Question     nvarchar(1000) = NULL
    ,@GeneratedSql nvarchar(max) = NULL
    ,@RowsReturned int           = 0
    ,@Ms           int           = 0
    ,@InputTokens  int           = 0
    ,@OutputTokens int           = 0
    ,@Status       varchar(20)
    ,@Error        nvarchar(500) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.AI_Ask_Log (CompanyId, UserName, Question, GeneratedSql, RowsReturned, Ms, InputTokens, OutputTokens, Status, Error)
    VALUES (@CompanyId, @UserName, @Question, @GeneratedSql, @RowsReturned, @Ms, @InputTokens, @OutputTokens, @Status, @Error);
END
GO

/* ---------------------------------------------------------------- menu entry: Accounts -> Ask Your Data */
IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'MemberList.aspx')
    RAISERROR('MemberList.aspx not found in User_RoleAccessMaster - menu entry NOT added.', 16, 1)
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT 'Ask Your Data', 'AskData.aspx', '', '', '', s.GroupName, ISNULL(s.Sort, 0) + 8, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = 'MemberList.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = 'AskData.aspx' AND x.CompanyID = s.CompanyID);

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
    WHERE n.ForMenu = ''AskData.aspx''
      AND d.RoleId <> 15
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql;
END
GO

/* ---------------------------------------------------------------- check */
SELECT v.ViewName, Columns = (SELECT COUNT(*) FROM sys.columns c WHERE c.object_id = OBJECT_ID('dbo.' + v.ViewName)) FROM dbo.AI_Ask_Views v ORDER BY v.SortOrder;

SELECT m.ForMenu, m.MenuName, m.CompanyID, COUNT(d.RoleId) AS Roles
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu = 'AskData.aspx'
GROUP BY m.ForMenu, m.MenuName, m.CompanyID;
GO

SET NOEXEC OFF;
GO

/* ---------------------------------------------------------------- OPTIONAL: a read-only login for the generated queries (server)
   Run as an administrator (change the password), then set AskAI_ConnectionString in Web.config to this login.

   CREATE LOGIN ksvj_ask WITH PASSWORD = '__STRONG_PASSWORD_HERE__', CHECK_POLICY = ON;
   USE KSVJClone;
   CREATE USER ksvj_ask FOR LOGIN ksvj_ask;
   GRANT SELECT ON dbo.vAI_Members TO ksvj_ask;
   GRANT SELECT ON dbo.vAI_MemberFees TO ksvj_ask;
   GRANT SELECT ON dbo.vAI_Vouchers TO ksvj_ask;
   GRANT SELECT ON dbo.vAI_AccountTransactions TO ksvj_ask;
   GRANT SELECT ON dbo.vAI_ChartOfAccounts TO ksvj_ask;
   ---------------------------------------------------------------- */

PRINT 'KSVJ server update parts 6 and 7 finished.';
GO

-- final check of parts 6 and 7
SELECT 'tb_member_fee_gen_log' AS Item, CASE WHEN OBJECT_ID('dbo.tb_member_fee_gen_log') IS NULL THEN 'MISSING' ELSE 'ok' END AS State
UNION ALL SELECT 'sp_Month_Detail_ensure', CASE WHEN OBJECT_ID('dbo.sp_Month_Detail_ensure') IS NULL THEN 'MISSING' ELSE 'ok' END
UNION ALL SELECT 'fee slab covering 2026', CASE WHEN EXISTS (SELECT 1 FROM dbo.tb_member_monthly_fee_slab WHERE CompanyID = 1 AND EDate >= '2026-12-31') THEN 'ok' ELSE 'MISSING' END
UNION ALL SELECT 'AI_Ask_Views', CASE WHEN OBJECT_ID('dbo.AI_Ask_Views') IS NULL THEN 'MISSING' ELSE 'ok' END
UNION ALL SELECT 'vAI_Members', CASE WHEN OBJECT_ID('dbo.vAI_Members') IS NULL THEN 'MISSING' ELSE 'ok' END
UNION ALL SELECT 'menu: AskData.aspx', CASE WHEN EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu='AskData.aspx') THEN 'ok' ELSE 'MISSING' END;
GO

/* ################################################################
   PART: 8 Month Update page   (source file: month_update_page.sql)
   ################################################################ */
/* ==========================================================================
   Month Update page (Setup -> Member -> Month Update)
   Run once on the website database (KSVJClone). Safe to run again. Needs SQL\monthly_fee_catchup.sql (sp_Month_Detail_ensure,
   sp_tb_member_fee_gen_auto, tb_member_fee_gen_log) to have been run before.
   Adds dbo.Month_Detail_List (the months with the number of members charged in each) and the menu entry,
   given to the roles that have the Member Monthly Fee Slab page.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.Month_Detail_List', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.Month_Detail_List AS RETURN 0');
GO
ALTER PROCEDURE dbo.Month_Detail_List
(
     @CompanyID VARCHAR(100) = '1'
    ,@Months    INT          = 36            -- newest N months (0 = all months that have dates)
)
AS
BEGIN
    SET NOCOUNT ON;
    IF @Months IS NULL OR @Months < 0 SET @Months = 36;

    SELECT  d.MonthID
          , d.[Year]
          , d.MonthName
          , d.StartingDate
          , d.EndingDate
          , MembersCharged = ISNULL(c.Members, 0)
          , TotalCharged   = ISNULL(c.Amount, 0)
          , FeeStatus      = CASE WHEN d.StartingDate > CONVERT(date, GETDATE()) THEN 'Not started'
                                  WHEN ISNULL(c.Members, 0) = 0 THEN 'Not generated'
                                  ELSE 'Generated' END
    FROM (SELECT TOP (CASE WHEN @Months = 0 THEN 100000 ELSE @Months END) *
          FROM dbo.Month_Detail
          WHERE StartingDate IS NOT NULL
          ORDER BY StartingDate DESC) d
    OUTER APPLY (SELECT Members = COUNT(DISTINCT f.MemberID),
                        Amount  = SUM(CONVERT(decimal(18, 2), f.Debit))
                 FROM dbo.tb_member_monthly_fee f
                 JOIN dbo.tb_member_mst m ON m.memberId = f.MemberID
                 WHERE CONVERT(varchar(20), m.CompanyID) = @CompanyID
                   AND f.TransType = '3' AND f.SupportId = '21' AND f.Debit > 0
                   AND f.TransDate >= d.StartingDate AND f.TransDate <= d.EndingDate) c
    ORDER BY d.StartingDate DESC;
END
GO

/* ---------------------------------------------------------------- menu entry: Setup -> Member -> Month Update */
IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'MemberMonthlyFeeSlab.aspx')
    RAISERROR('MemberMonthlyFeeSlab.aspx not found in User_RoleAccessMaster - menu entry NOT added.', 16, 1)
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT 'Month Update', 'MemberMonthDetail.aspx', s.ForNew, s.ForUpdate, s.ForDelete, s.GroupName, ISNULL(s.Sort, 0) + 1, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = 'MemberMonthlyFeeSlab.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = 'MemberMonthDetail.aspx' AND x.CompanyID = s.CompanyID);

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
    WHERE n.ForMenu = ''MemberMonthDetail.aspx''
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql;
END
GO

-- check
EXEC dbo.Month_Detail_List @CompanyID = '1', @Months = 6;

SELECT m.ForMenu, m.MenuName, m.GroupName, m.CompanyID, COUNT(d.RoleId) AS Roles
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu IN ('MemberMonthDetail.aspx', 'MemberMonthlyFeeSlab.aspx')
GROUP BY m.ForMenu, m.MenuName, m.GroupName, m.CompanyID;
GO

SET NOEXEC OFF;
GO

SELECT 'Month_Detail_List' AS Item, CASE WHEN OBJECT_ID('dbo.Month_Detail_List') IS NULL THEN 'MISSING' ELSE 'ok' END AS State
UNION ALL SELECT 'menu: MemberMonthDetail.aspx', CASE WHEN EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu='MemberMonthDetail.aspx') THEN 'ok' ELSE 'MISSING' END;
GO

/* ################################################################
   PART: 9 Member Donation History menu entry   (source file: member_donation_history_menu.sql)
   ################################################################ */
/* ==========================================================================
   Member Donation History (Member menu, after Member List) - menu entry
   Run once on the website database (KSVJClone). Safe to run again.
   The page picks any member and opens that member's donation history (MemberFeeReceipt.aspx).
   Given to the staff roles that have the Member List menu (not the member role 15).
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'MemberList.aspx')
    RAISERROR('MemberList.aspx not found in User_RoleAccessMaster - menu entry NOT added.', 16, 1)
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT 'Member Donation History', 'MemberDonationHistory.aspx', '', '', '', s.GroupName, ISNULL(s.Sort, 0) + 1, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = 'MemberList.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = 'MemberDonationHistory.aspx' AND x.CompanyID = s.CompanyID);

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
    WHERE n.ForMenu = ''MemberDonationHistory.aspx''
      AND d.RoleId <> 15
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql;
END
GO

-- check
SELECT m.ForMenu, m.MenuName, m.GroupName, m.CompanyID, COUNT(d.RoleId) AS Roles
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu IN ('MemberDonationHistory.aspx', 'MemberList.aspx')
GROUP BY m.ForMenu, m.MenuName, m.GroupName, m.CompanyID;
GO

SET NOEXEC OFF;
GO

/* ################################################################
   PART: 10 Member search by member type   (source file: member_search_type.sql)
   ################################################################ */
/* ==========================================================================
   Member List search: also finds the member TYPE by its name (Member / DOJ / Overseas ... from tb_member_category),
   e.g. typing "oversea" lists the Overseas members. Everything else is unchanged (membership no, name, father name,
   family, CNIC, cell, blood group). Run once on the website database (KSVJClone). Safe to run again.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

ALTER PROCEDURE [dbo].[sp_tb_member_mst_search]
(
     @SearchText  varchar(500) = NULL
    ,@CompanyID   varchar(10)  = NULL
    ,@MemberID    varchar(10)  = '0'
)
AS
BEGIN
    SET NOCOUNT ON;

    IF @SearchText IS NULL OR @SearchText = ''
        SET @SearchText = '%';
    ELSE
        SET @SearchText = '%' + @SearchText + '%';

    IF @MemberID IS NULL
        SET @MemberID = '0';

    SELECT a.*
         , MemberFamilyName = d.FamilyName
         , Statu = CASE WHEN a.Status = '0' THEN 'Active' ELSE 'Inactive' END
         , Gender1 = CASE WHEN a.Gender = '0' THEN 'Male' ELSE 'Female' END
         , c.BloodGroup
         , Member = ISNULL(a.MemberName,'') + ' / '
                  + REPLACE(ISNULL(a.MemberFatherName,'') + ' (' + ISNULL(f.MemberShipNo,'') + ')','()','')
                  + ' / ' + ISNULL(d.FamilyName,'')
         , DOJ = CASE WHEN a.DughterOfJamat = '0' THEN 'No' ELSE 'Yes' END
         , MemberFatherName1 = REPLACE(ISNULL(a.MemberFatherName,'') + ' (' + ISNULL(f.MemberShipNo,'') + ')','()','')
         , FatherMemberShipNo = REPLACE(' (' + ISNULL(f.MemberShipNo,'') + ')','()','')
         , MemberName1 = ISNULL(a.MemberTitle,'') + ' ' + a.MemberName
         , Dues = ISNULL(CONVERT(numeric(18,2), fee.Balance), 0)
         , PicPath1 = ISNULL(a.PicPath, '~/Admin/Images/avatar.jpg')
         , Age181 = 'Age: ' + ISNULL(CONVERT(varchar(100), a.Age18), 'Error')
    FROM tb_member_mst a
    JOIN tb_member_family_mst d ON a.FamilyID = d.FamilyID
    LEFT JOIN tb_member_BloodGroup c ON a.BloodGroupid = c.BloodGroupID
    LEFT JOIN tb_member_mst f ON f.memberId = a.FatherMemberID AND f.CompanyID = a.CompanyID
    LEFT JOIN tb_member_category cat ON CONVERT(varchar(20), cat.CategoryID) = CONVERT(varchar(20), a.DughterOfJamat)
    OUTER APPLY (
        SELECT Balance = SUM(mf.Debit) - SUM(mf.Credit)
        FROM tb_member_monthly_fee mf
        WHERE mf.MemberID = a.memberID
          AND mf.SupportID = 21
          AND mf.Locked = 1
    ) fee
    WHERE (a.MemberShipNo     LIKE @SearchText
        OR a.MemberName       LIKE @SearchText
        OR a.MemberFatherName LIKE @SearchText
        OR d.FamilyName       LIKE @SearchText
        OR a.CNICNo           LIKE @SearchText
        OR a.CellNo           LIKE @SearchText
        OR c.BloodGroup       LIKE @SearchText
        OR cat.Category       LIKE @SearchText)
      AND a.CompanyID = @CompanyID
      AND a.del = '0'
      AND (@MemberID = '0' OR a.MemberID = @MemberID)
    ORDER BY a.Status, a.MemberShipNo ASC;
END
GO

-- check: "oversea" now finds the Overseas member(s); the plain list is unchanged
EXEC sp_tb_member_mst_search @SearchText = 'oversea', @CompanyID = '1';
SELECT TotalMembers = COUNT(*) FROM tb_member_mst WHERE CompanyID = 1 AND del = '0';
GO

SET NOEXEC OFF;
GO

/* ################################################################
   PART: 11 Generate the fee of one member from a month   (source file: member_fee_generate_from.sql)
   ################################################################ */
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

/* ################################################################
   PART: 12 One CNIC = one membership, Delete only tags   (source file: member_cnic_unique.sql)
   ################################################################ */
/* ==========================================================================
   One CNIC = one membership, and "Delete" only tags the member
   Run once on the website database (KSVJClone). Safe to run again. BACK UP FIRST.

   1. dbo.fn_CnicKey        the 13 digits of a CNIC ("42201-1234567-1" -> 4220112345671); NULL when it is not 13 digits, so
                            placeholders such as 'N/A' or half-filled numbers are never treated as a duplicate.
   2. sp_tb_member_mst_chk  (called by the member add / edit / delete procedures)
        insert : refused when another member (not deleted) already has the same CNIC
        update : refused when the CNIC is CHANGED to one that another member already has (a member whose CNIC is not changed
                 can still be edited, so the old duplicates in the data do not block the work on them)
        delete : "Delete" only sets Del = '1' (the record and its fee / wife / child history stay in the database);
                 the old rule "refuse when the member has fee, wife or child records" belonged to a real delete and is removed
   3. sp_tb_member_mst_chk_cnic  (registration form) : same rule, deleted members are not counted.
   Members that were already saved twice with the same CNIC are listed at the end (clean them up from Member Manage).
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.fn_CnicKey', 'FN') IS NOT NULL DROP FUNCTION dbo.fn_CnicKey;
GO
CREATE FUNCTION dbo.fn_CnicKey (@c varchar(100))
RETURNS varchar(13)
AS
BEGIN
    DECLARE @d varchar(100) = REPLACE(REPLACE(REPLACE(ISNULL(@c, ''), '-', ''), ' ', ''), '.', '');
    RETURN CASE WHEN LEN(@d) = 13 AND @d NOT LIKE '%[^0-9]%' THEN @d END;
END
GO

ALTER Procedure [dbo].[sp_tb_member_mst_chk]
(
	 @dbaction varchar(255)
     ,@memberId        Varchar(500)=NULL
     ,@MemberShipNo        Varchar(500)=NULL
     ,@MemberName        Varchar(500)=NULL
     ,@MemberFatherName        Varchar(500)=NULL
     ,@PostalAddress        Varchar(500)=NULL
     ,@Territory        Varchar(500)=NULL
     ,@CellNo        Varchar(500)=NULL
     ,@EmailID        Varchar(500)=NULL
     ,@CNICNo        Varchar(500)=NULL
     ,@BloodGroupID        Varchar(500)=NULL
     ,@DOB        Varchar(500)=NULL
     ,@MemberShipDt        Varchar(500)=NULL
     ,@Gender        Varchar(500)=NULL
     ,@Status        Varchar(500)=NULL
     ,@FamilyID        Varchar(500)=NULL
     ,@CompanyID        Varchar(500)=NULL
     ,@DeathOn        Varchar(500)=NULL
     ,@Remarks        Varchar(500)=NULL
     ,@PicPath        Varchar(500)=NULL
	 ,@QRCode		  varchar(500)=NULL
) as


Begin
declare	@errornumber		int,
         @errormessage varchar(400),
         @newKey varchar(13),
         @otherNo varchar(100),
         @otherName varchar(500)

set @newKey = dbo.fn_CnicKey(@CNICNo)


if @dbaction = 'update'
  begin

     if not exists(select 1 from tb_member_mst where memberid = @memberId )
     begin
         select @errornumber = 99999
         select @errormessage = 'Update failed because record does not exist in table.';
         Throw @errornumber, @errormessage,1;
         return @errornumber
     end

     -- one CNIC = one membership: only when the CNIC is changed to one that another (not deleted) member already has
     if @newKey is not null
        and isnull(dbo.fn_CnicKey((select CNICNo from tb_member_mst where memberid = @memberId)), '') <> @newKey
     begin
         select top 1 @otherNo = MemberShipNo, @otherName = MemberName
         from tb_member_mst
         where Del = '0' and memberId <> @memberId and dbo.fn_CnicKey(CNICNo) = @newKey
         order by memberId

         if @otherNo is not null
         begin
             select @errornumber = 99999
             select @errormessage = 'This CNIC already has a membership (' + @otherNo + ' - ' + isnull(@otherName, '') + '). One CNIC can have only one membership.';
             Throw @errornumber, @errormessage,1;
             return @errornumber
         end
     end
   end

if @dbaction = 'updatePic'
  begin

     if not exists(select 1 from tb_member_mst where memberid = @memberId )
     begin
         select @errornumber = 99999
         select @errormessage = 'Update failed because record does not exist in table.';
         Throw @errornumber, @errormessage,1;
         return @errornumber
     end
   end

   if @dbaction = 'updateQRCode'
  begin

     if not exists(select 1 from tb_member_mst where memberid = @memberId )
     begin
         select @errornumber = 99999
         select @errormessage = 'Update failed because record does not exist in table.';
         Throw @errornumber, @errormessage,1;
         return @errornumber
     end
   end

if @dbaction = 'insert'

 begin
	-- insert
	set @dbaction = 'insert'

     if exists ( select 1 from tb_member_mst where  memberid = @memberId )
     begin
         select @errornumber = 99999
         select @errormessage = 'Insert failed because record already exists in table.';
         Throw @errornumber, @errormessage,1;
         return @errornumber
     end

     -- one CNIC = one membership
     if @newKey is not null
     begin
         select top 1 @otherNo = MemberShipNo, @otherName = MemberName
         from tb_member_mst
         where Del = '0' and dbo.fn_CnicKey(CNICNo) = @newKey
         order by memberId

         if @otherNo is not null
         begin
             select @errornumber = 99999
             select @errormessage = 'This CNIC already has a membership (' + @otherNo + ' - ' + isnull(@otherName, '') + '). One CNIC can have only one membership.';
             Throw @errornumber, @errormessage,1;
             return @errornumber
         end
     end
 end


if @dbaction = 'delete'

 begin
     -- "Delete" only tags the member (Del = '1'); fee / wife / child history stays in the database, so it is allowed
     -- for members that have such records too.
     if not exists ( select 1 from tb_member_mst where  memberid = @memberId and CompanyID=@CompanyID )
     begin
         select @errornumber = 99999
         select @errormessage = 'Delete failed because record does not exist in table.';
         Throw @errornumber, @errormessage,1;
         return @errornumber
     end
 end


return 0
End
GO

ALTER PROCEDURE [dbo].[sp_tb_member_mst_chk_cnic]
    @CNICNo VARCHAR(100)
   ,@IncludePending BIT = 1      -- 1 = also registrations waiting for approval (registration form); 0 = members only (approval)
AS
BEGIN
    SET NOCOUNT ON;

    -- registration form: is there already a (not deleted) member, or a registration waiting for approval, with this CNIC?
    IF dbo.fn_CnicKey(@CNICNo) IS NOT NULL
       AND (EXISTS (SELECT 1 FROM tb_member_mst WHERE Del = '0' AND dbo.fn_CnicKey(CNICNo) = dbo.fn_CnicKey(@CNICNo))
            OR (@IncludePending = 1 AND EXISTS (SELECT 1 FROM tb_member_mst_temp WHERE NewRegisterationFlag = 1 AND dbo.fn_CnicKey(CNICNo) = dbo.fn_CnicKey(@CNICNo))))
        SELECT 1 AS IsExists;
    ELSE IF dbo.fn_CnicKey(@CNICNo) IS NULL
       AND ISNULL(@CNICNo, '') NOT IN ('', 'N/A')
       AND EXISTS (SELECT 1 FROM tb_member_mst WHERE Del = '0' AND CNICNo = @CNICNo)
        SELECT 1 AS IsExists;
    ELSE
        SELECT 0 AS IsExists;
END
GO

-- members that already share a CNIC (not changed by this script): clean them up from Member Manage
SELECT DuplicateCNIC = m.CNICNo, m.memberId, m.MemberShipNo, m.MemberName, m.Status, m.DughterOfJamat
FROM tb_member_mst m
WHERE m.Del = '0' AND dbo.fn_CnicKey(m.CNICNo) IN
      (SELECT dbo.fn_CnicKey(CNICNo) FROM tb_member_mst WHERE Del = '0' AND dbo.fn_CnicKey(CNICNo) IS NOT NULL
       GROUP BY dbo.fn_CnicKey(CNICNo) HAVING COUNT(*) > 1)
ORDER BY dbo.fn_CnicKey(m.CNICNo), m.memberId;
GO

SET NOEXEC OFF;
GO

/* ################################################################
   PART: 13 Registration / update information: one CNIC = one membership   (source file: member_cnic_requests.sql)
   ################################################################ */
/* ==========================================================================
   New registration / update information: one CNIC = one membership
   Run once on the website database (KSVJClone) AFTER member_cnic_unique.sql (needs dbo.fn_CnicKey). Safe to run again.

   Every registration (Mode NEW) and every update request (Mode UPD, and UPLOAD when the admin applies it) goes through
   sp_tb_member_mst_temp. A guard at the top of that procedure refuses a CNIC that
     - already belongs to another member (not deleted), or
     - belongs to a registration that is waiting for approval,
   with a clear message. dbo.fn_CnicKey ignores dashes / spaces; 'N/A' and incomplete numbers are never treated as duplicates;
   a member whose CNIC is not changed can still send an update (the old duplicates in the data do not block him).
   Only the guard block was added to the procedure; nothing else in it changed.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.fn_CnicKey', 'FN') IS NULL
BEGIN
    RAISERROR('Run member_cnic_unique.sql first (dbo.fn_CnicKey is missing). Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO
/*====================================================================
  6) MASTER  (COPY | UPD | UPLOAD)  -- unchanged logic; cascades DEL via
     each detail UPLOAD's delete step
====================================================================*/
ALTER PROCEDURE [dbo].[sp_tb_member_mst_temp]
(
     @Mode              varchar(20)  = NULL   -- COPY | UPD | UPLOAD
    ,@memberId          varchar(500) = NULL
    ,@MemberShipNo      varchar(500) = NULL
    ,@MemberName        varchar(500) = NULL
    ,@MemberFatherName  varchar(500) = NULL
    ,@PostalAddress     varchar(500) = NULL
    ,@CellNo            varchar(500) = NULL
    ,@EmailID           varchar(500) = NULL
    ,@CNICNo            varchar(500) = NULL
    ,@BloodGroupid      varchar(500) = NULL
    ,@DOB               varchar(500) = NULL
	,@TransDate               varchar(500) = NULL
    ,@MemberShipDt      varchar(500) = NULL
    ,@Gender            varchar(500) = NULL
    ,@Status            varchar(500) = NULL
    ,@FamilyID          varchar(500) = NULL
    ,@CompanyID         varchar(500) = NULL
    ,@PicPath           varchar(500) = NULL
    ,@DughterofJamat    varchar(100) = NULL
    ,@MemberFatherID    varchar(100) = NULL
    ,@MemberTitle       varchar(100) = NULL
    ,@MaritalStatus     varchar(100) = NULL
    ,@EducationID       varchar(100) = NULL
    ,@OccupationID      varchar(100) = NULL
    ,@FromCountryID     varchar(500) = NULL
    ,@FromCityID        varchar(500) = NULL
	,@ReferenceID        varchar(500) = NULL
	,@ReferenceNum    varchar(500) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @err varchar(2000);
    DECLARE @rtn int, @dbaction varchar(255);

    ------------------------------------------------------------------ one CNIC = one membership
    -- NEW (registration), UPD (update request), UPLOAD (update request applied): the CNIC must not belong to another member
    -- (not deleted) nor to a registration that is waiting for approval. dbo.fn_CnicKey ignores dashes / spaces and returns NULL for
    -- 'N/A' and incomplete numbers. A member whose CNIC is not changed can still send an update (old duplicates do not block him).
    IF @Mode IN ('NEW', 'UPD', 'UPLOAD')
    BEGIN
        DECLARE @ck varchar(13), @isReg bit, @self varchar(20), @oNo varchar(100), @oName varchar(500), @cm varchar(400);

        SET @isReg = CASE WHEN @Mode = 'NEW' THEN 1
                          WHEN EXISTS (SELECT 1 FROM dbo.tb_member_mst_temp WHERE memberId = @memberId AND NewRegisterationFlag = 1) THEN 1
                          ELSE 0 END;
        SET @ck   = dbo.fn_CnicKey(CASE WHEN @Mode = 'UPLOAD' THEN (SELECT CNICNo FROM dbo.tb_member_mst_temp WHERE memberId = @memberId) ELSE @CNICNo END);
        SET @self = CASE WHEN @isReg = 1 THEN '' ELSE CONVERT(varchar(20), @memberId) END;

        IF @ck IS NOT NULL AND @isReg = 0
           AND EXISTS (SELECT 1 FROM dbo.tb_member_mst WHERE CONVERT(varchar(20), memberId) = @self AND dbo.fn_CnicKey(CNICNo) = @ck)
            SET @ck = NULL;     -- CNIC not changed

        IF @ck IS NOT NULL
        BEGIN
            SELECT TOP 1 @oNo = MemberShipNo, @oName = MemberName
            FROM dbo.tb_member_mst
            WHERE Del = '0' AND dbo.fn_CnicKey(CNICNo) = @ck AND CONVERT(varchar(20), memberId) <> @self
            ORDER BY memberId;

            IF @oNo IS NOT NULL
            BEGIN
                SET @cm = 'This CNIC already has a membership (' + @oNo + ' - ' + ISNULL(@oName, '') + '). One CNIC can have only one membership.';
                ;THROW 99990, @cm, 1;
            END

            IF EXISTS (SELECT 1 FROM dbo.tb_member_mst_temp
                       WHERE NewRegisterationFlag = 1 AND dbo.fn_CnicKey(CNICNo) = @ck
                         AND CONVERT(varchar(20), memberId) <> CASE WHEN @isReg = 1 THEN ISNULL(@memberId, '') ELSE '' END)
            BEGIN
                ;THROW 99990, 'A registration with this CNIC is already waiting for approval. One CNIC can have only one membership.', 1;
            END
        END
    END

    ------------------------------------------------------------------ COPY (stage)
    IF @Mode = 'COPY'
    BEGIN
        BEGIN TRY
            IF EXISTS (SELECT 1 FROM dbo.tb_member_mst_temp WHERE MemberID = @memberId)
                RETURN 0;   -- already staged; resume existing edit

            INSERT INTO dbo.tb_member_mst_temp
            (
                memberId, CompanyID, TransDate, MemberShipDt, MemberShipNo, MemberTitle,
                MemberName, MemberFatherName, FatherMemberID, FamilyID, FromCountryID,
                FromCityID, PostalAddress, CellNo, EmailID, CNICNo, BloodGroupID,
                 DOB, Gender, Status,PicPath, QRCode, Del,DughterOfJamat,
                MaritalStatus, Age18, Age18Dt,CurrentCountry,
                CurrentCity, IsUpdatedFlag, NewRegisterationFlag
            )
            SELECT
                memberId, CompanyID, TransDate, MemberShipDt, MemberShipNo, MemberTitle,
                MemberName, MemberFatherName, FatherMemberID, FamilyID, FromCountryID,
                FromCityID,PostalAddress, CellNo, EmailID, CNICNo, BloodGroupID,
                DOB, Gender, Status, PicPath, QRCode, Del, DughterOfJamat,MaritalStatus,
                DATEDIFF(YEAR, DOB, GETDATE()) -
                    CASE
                        WHEN DATEPART(MONTH, DOB) > DATEPART(MONTH, GETDATE())
                          OR (DATEPART(MONTH, DOB) = DATEPART(MONTH, GETDATE())
                              AND DATEPART(DAY, DOB) > DATEPART(DAY, GETDATE()))
                        THEN 1 ELSE 0
                    END,
                CASE WHEN DOB IS NOT NULL THEN DATEADD(YEAR, 18, DOB) - 1 ELSE NULL END,
                 CurrentCountry, CurrentCity,
                IsUpdatedFlag, NewRegisterationFlag
            FROM dbo.tb_member_mst
            WHERE memberId = @memberId;

            DELETE FROM tb_member_edu_det_temp          WHERE memberId = @memberId;
            DELETE FROM tb_member_professional_det_temp WHERE memberId = @memberId;
            DELETE FROM tb_member_wife_det_temp         WHERE memberId = @memberId;
            DELETE FROM tb_member_child_det_temp        WHERE memberId = @memberId;

            EXEC dbo.sp_tb_member_wife_det_temp         @MemberID = @memberId, @Mode = 'COPY';
            EXEC dbo.sp_tb_member_child_det_temp        @MemberID = @memberId, @Mode = 'COPY';
            --EXEC dbo.sp_tb_member_living_det_temp       @MemberID = @memberId, @Mode = 'COPY';
            EXEC dbo.sp_tb_member_professional_det_temp @MemberID = @memberId, @Mode = 'COPY';
            EXEC dbo.sp_tb_member_edu_det_temp          @MemberID = @memberId, @Mode = 'COPY';

            RETURN 0;
        END TRY
        BEGIN CATCH
            SET @err = 'MASTER COPY error: ' + ERROR_MESSAGE();
            ;THROW 99991, @err, 1;
        END CATCH
    END

    ------------------------------------------------------------------ UPD (edit temp)
    IF @Mode = 'UPD'
    BEGIN
        --SET @dbaction = 'update';
        --EXEC @rtn = sp_tb_member_mst_chk
        --      @dbaction=@dbaction, @memberId=@memberId, @MemberShipNo=@MemberShipNo
        --    , @MemberName=@MemberName, @MemberFatherName=@MemberFatherName
        --    , @PostalAddress=@PostalAddress,@CellNo=@CellNo
        --    , @EmailID=@EmailID, @CNICNo=@CNICNo, @BloodGroupid=@BloodGroupid
        --    , @DOB=@DOB, @MemberShipDt=@MemberShipDt, @Gender=@Gender, @Status=@Status
        --    , @FamilyID=@FamilyID, @CompanyID=@CompanyID,@PicPath=@PicPath;

        --IF @rtn != 0
        --    RETURN @rtn;

        BEGIN TRY
            BEGIN TRAN;
            UPDATE tb_member_mst_temp SET
                 MemberShipNo     = @MemberShipNo
                ,MemberName       = @MemberName
                ,MemberFatherName = @MemberFatherName
                ,PostalAddress    = @PostalAddress
                ,CellNo           = @CellNo
                ,EmailID          = @EmailID
                ,CNICNo           = @CNICNo
                ,BloodGroupID     = @BloodGroupID
                ,DOB              = @DOB
                ,MemberShipDt     = @MemberShipDt
                ,Gender           = @Gender
                ,Status           = @Status
                ,FamilyID         = @FamilyID
                ,CompanyID        = @CompanyID
                --,PicPath        = @PicPath
                ,Del              = '0'
                ,DughterofJamat   = @DughterofJamat
                ,FatherMemberID   = @MemberFatherID
                ,MemberTitle      = @MemberTitle
                ,MaritalStatus    = @MaritalStatus
                ,FromCountryID    = @FromCountryID
                ,FromCityID       = @FromCityID
            WHERE memberId = @memberId;

            ---- cascade MaritalStatus to child TEMP (not live)
            --IF EXISTS (
            --    SELECT 1
            --    FROM tb_member_mst_temp a
            --    JOIN tb_member_child_det_temp b ON a.memberChildID = b.memberChildId
            --    WHERE a.memberId = @memberId
            --      AND a.MaritalStatus <> b.MaritalStatus
            --      AND a.CompanyID = b.CompanyID
            --)
            --BEGIN
            --    UPDATE b SET b.MaritalStatus = @MaritalStatus
            --    FROM tb_member_mst_temp a
            --    JOIN tb_member_child_det_temp b ON a.memberChildID = b.memberChildId
            --    WHERE a.memberId = @memberId
            --      AND a.MaritalStatus <> b.MaritalStatus
            --      AND a.CompanyID = b.CompanyID;
            --END

            COMMIT TRAN;
            SELECT @memberId;
            RETURN 0;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRAN;
            SET @err = 'MASTER UPD error: ' + ERROR_MESSAGE();
            ;THROW 99992, @err, 1;
        END CATCH
    END

    
    ------------------------------------------------------------------ UPD (edit temp)
    IF @Mode = 'NEW'
    BEGIN TRY
        BEGIN TRAN;

		    DECLARE @NewMemberID INT;

    -- Get next MemberID from sequence
    SET @NewMemberID = NEXT VALUE FOR dbo.MemberTempSequence;

            INSERT INTO tb_member_mst_temp
            (
                  memberId,MemberName, MemberFatherName
                ,PostalAddress, CellNo, EmailID, CNICNo
                ,BloodGroupID, DOB, MemberShipDt, Gender
                ,Status,FamilyID, CompanyID, TransDate
                --, PicPath
                ,Del, DughterofJamat, FatherMemberID, MemberTitle
                ,MaritalStatus, FromCountryID, FromCityID,ReferenceID,ReferenceNum,NewRegisterationFlag
            )
            VALUES
            (
                 @NewMemberID,@MemberName
                ,@MemberFatherName, @PostalAddress, @CellNo
                ,@EmailID, @CNICNo, @BloodGroupID, @DOB
                ,@MemberShipDt, @Gender, @Status,@FamilyID, @CompanyID, @TransDate
                --,@PicPath
                ,'0', @DughterofJamat, @MemberFatherID, @MemberTitle
                ,@MaritalStatus, @FromCountryID, @FromCityID,@ReferenceID,@ReferenceNum,'1'
            );

    COMMIT TRAN;
    --SELECT MemberId=@@IDENTITY;

	-- Return the newly generated MemberID
    SELECT MemberId = @NewMemberID;

    RETURN 0;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRAN;
    SET @err = 'MASTER INS error: ' + ERROR_MESSAGE();
    ;THROW 99991, @err, 1;
END CATCH

    ------------------------------------------------------------------ UPLOAD (master row only)
    -- NOTE: master-only now. The cascade of detail UPLOADs and the temp
    -- cleanup are done by the orchestrator sp_tb_member_mst_temp_upload,
    -- which calls this proc as one of the six.
    IF @Mode = 'UPLOAD'
    BEGIN
        BEGIN TRY
            UPDATE L
            SET  L.MemberShipNo     = T.MemberShipNo
                ,L.MemberName       = T.MemberName
                ,L.MemberFatherName = T.MemberFatherName
                ,L.PostalAddress    = T.PostalAddress
                ,L.CellNo           = T.CellNo
                ,L.EmailID          = T.EmailID
                ,L.CNICNo           = T.CNICNo
                ,L.BloodGroupID     = T.BloodGroupID
                ,L.DOB              = T.DOB
                ,L.MemberShipDt     = T.MemberShipDt
                ,L.Gender           = T.Gender
                ,L.Status           = T.Status
                ,L.FamilyID         = T.FamilyID
                ,L.CompanyID        = T.CompanyID
                ,L.Del              = T.Del
                ,L.DughterOfJamat   = T.DughterOfJamat
                ,L.FatherMemberID   = T.FatherMemberID
                ,L.MemberTitle      = T.MemberTitle
                ,L.MaritalStatus    = T.MaritalStatus
                ,L.FromCountryID    = T.FromCountryID
                ,L.FromCityID       = T.FromCityID
                ,L.PicPath        = T.PicPath   
            FROM dbo.tb_member_mst L
            INNER JOIN dbo.tb_member_mst_temp T ON T.memberId = L.memberId
            WHERE T.memberId = @memberId;

            RETURN 0;
        END TRY
        BEGIN CATCH
            SET @err = 'MASTER UPLOAD error: ' + ERROR_MESSAGE();
            ;THROW 99993, @err, 1;
        END CATCH
    END

    ;THROW 99998, 'Invalid @Mode. Use COPY, UPD or UPLOAD.', 1;
END
GO

SET NOEXEC OFF;
GO

/* ################################################################
   PART: 14 Email History   (source file: email_history.sql)
   ################################################################ */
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


/* ################################################################
   PART: 15 WhatsApp History   (source file: whatsapp_history.sql)
   ################################################################ */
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


/* ################################################################
   PART: 16 Receipts hit the account ledger, with member / nature tag   (source file: receipt_ledger_posting.sql)
   ################################################################ */
/* ==========================================================================
   Receipts (Donation History -> "Save & Lock") hit the ACCOUNT LEDGER, with a member / nature tag
   Run once on the website database (KSVJClone). Safe to run again. BACK UP FIRST.

   Before: "Save & Lock" created the receipt voucher (header + the income line) but left it UNPOSTED (IsPost = 0) and wrote
           nothing to Account_Transaction, so the receipt never appeared in the Accounts Ledger.
   Now   : locking a receipt creates the voucher AND posts it: two ledger lines in Account_Transaction (the ledger reads this table)
             Dr  Received-in account (the Debit Account chosen on the receipt: cash / bank)
             Cr  Income account of the receipt nature (tb_member_support_mst.RAccount)
           and IsPost = 1 - the same shape as the posted receipt vouchers that came from the old system.
           Unlock / Unpost already delete the voucher with its ledger lines (sp_tb_member_fee_unLock), so the ledger follows.
           If the voucher cannot be posted (no income account for the nature, account is a group account, no fiscal year for the date)
           the receipt goes back to unlocked and the reason is shown, instead of staying locked without a ledger entry.

   TAG: every receipt ledger line (and voucher) carries MemberId, MemberShipNo, NatureId, NatureName
        (Account_Transaction.*, Account_VoucherEMaster.MemberId / NatureId). The Accounts Ledger can filter on Member and Nature
        (AccountLedger @MemberId / @NatureId). The old receipt vouchers are tagged by this script as well.

   Needs: the tables / procedures of the member fee receipts (sp_tb_member_monthly_fee_ins / _upd, sp_tb_Member_CreateReceiptVoucher ...).
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---------------------------------------------------------------- 1. tag columns */
IF COL_LENGTH('dbo.Account_Transaction', 'MemberId') IS NULL        ALTER TABLE dbo.Account_Transaction ADD MemberId int NULL;
IF COL_LENGTH('dbo.Account_Transaction', 'MemberShipNo') IS NULL    ALTER TABLE dbo.Account_Transaction ADD MemberShipNo varchar(50) NULL;
IF COL_LENGTH('dbo.Account_Transaction', 'NatureId') IS NULL        ALTER TABLE dbo.Account_Transaction ADD NatureId int NULL;
IF COL_LENGTH('dbo.Account_Transaction', 'NatureName') IS NULL      ALTER TABLE dbo.Account_Transaction ADD NatureName varchar(100) NULL;
IF COL_LENGTH('dbo.Account_VoucherEMaster', 'MemberId') IS NULL     ALTER TABLE dbo.Account_VoucherEMaster ADD MemberId int NULL;
IF COL_LENGTH('dbo.Account_VoucherEMaster', 'NatureId') IS NULL     ALTER TABLE dbo.Account_VoucherEMaster ADD NatureId int NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Transaction_Tag' AND object_id = OBJECT_ID('dbo.Account_Transaction'))
    CREATE INDEX IX_Account_Transaction_Tag ON dbo.Account_Transaction (MemberId, NatureId) INCLUDE (AccountIDNew, TransactionDate, VoucherId);
GO

/* ---------------------------------------------------------------- 2. post one receipt voucher to the ledger */
IF OBJECT_ID('dbo.sp_tb_Member_PostReceiptVoucher', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_tb_Member_PostReceiptVoucher AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_tb_Member_PostReceiptVoucher
(
     @VoucherId  bigint
    ,@CompanyID  varchar(100)
)
AS
BEGIN
    SET NOCOUNT ON;

    -- already posted (ledger lines exist): nothing to do
    IF EXISTS (SELECT 1 FROM dbo.Account_Transaction WHERE VoucherId = @VoucherId AND CONVERT(varchar(20), CompanyId) = @CompanyID)
    BEGIN
        UPDATE dbo.Account_VoucherEMaster SET IsPost = 1 WHERE VoucherId = @VoucherId AND ISNULL(IsPost, 0) <> 1;
        RETURN 0;
    END

    DECLARE @TD datetime, @Recv varchar(50), @Inc varchar(50), @Amt decimal(18,2), @DetailId bigint, @Narr nvarchar(4000),
            @FY int, @ChequeNo varchar(100), @MemberId int, @MemberNo varchar(50), @NatureId int, @NatureName varchar(100), @Cur int, @Cty int;

    SELECT @TD = m.VoucherDate, @Recv = m.AccountIDNew, @FY = m.FiscalYearId, @ChequeNo = m.ChequeNo, @Cur = m.Currencyid, @Cty = m.CountryId
    FROM dbo.Account_VoucherEMaster m
    WHERE m.VoucherId = @VoucherId AND CONVERT(varchar(20), m.CompanyId) = @CompanyID;

    IF @TD IS NULL
    BEGIN
        ;THROW 50020, 'The receipt voucher was not found, so it cannot be posted.', 1;
    END

    SELECT TOP 1 @Inc = d.AccountIDNew, @Amt = CONVERT(decimal(18,2), d.Credit), @DetailId = d.VoucherDetailId, @Narr = d.Narration
    FROM dbo.Account_VoucherEDetail d
    WHERE d.VoucherId = @VoucherId AND d.Credit > 0
    ORDER BY d.VoucherDetailId;

    -- the receipt: who and what (the tag)
    SELECT TOP 1 @MemberId = f.memberID, @MemberNo = mm.MemberShipNo, @NatureId = s.SupportId, @NatureName = s.SupportName
    FROM dbo.tb_member_monthly_fee f
    LEFT JOIN dbo.tb_member_mst mm ON mm.memberId = f.memberID
    LEFT JOIN dbo.tb_member_support_mst s ON s.SupportType = f.TransType AND s.SupportId = f.SupportId
    WHERE f.VoucherID = CONVERT(varchar(30), @VoucherId);

    IF ISNULL(@Recv, '') = ''
    BEGIN
        ;THROW 50021, 'The receipt cannot be posted: the Debit Account (received in) is missing.', 1;
    END

    IF ISNULL(@Inc, '') = '' OR ISNULL(@Amt, 0) <= 0
    BEGIN
        ;THROW 50022, 'The receipt cannot be posted: the receipt nature has no income account (Member Support: RAccount) or the amount is empty.', 1;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.Account_Master1 WHERE CONVERT(varchar(20), CompanyID) = @CompanyID AND AccountID = @Recv AND IsHeadAccount = 'N')
    BEGIN
        ;THROW 50023, 'The receipt cannot be posted: the Debit Account is not a transaction account of the chart of accounts.', 1;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.Account_Master1 WHERE CONVERT(varchar(20), CompanyID) = @CompanyID AND AccountID = @Inc AND IsHeadAccount = 'N')
    BEGIN
        ;THROW 50024, 'The receipt cannot be posted: the income account of the receipt nature is not a transaction account of the chart of accounts.', 1;
    END

    IF @FY IS NULL
        SELECT TOP 1 @FY = f.FiscalYearId FROM dbo.FiscalYear f
        WHERE CONVERT(varchar(20), f.CompanyID) = @CompanyID AND @TD >= f.StartDate AND @TD < DATEADD(DAY, 1, f.EndDate)
        ORDER BY f.StartDate DESC;

    IF @FY IS NULL
    BEGIN
        ;THROW 50025, 'The receipt cannot be posted: no fiscal year covers the receipt date.', 1;
    END

    SET @Cur = ISNULL(@Cur, 1);
    SET @Cty = ISNULL(@Cty, 161);

    -- Cr income account
    INSERT INTO dbo.Account_Transaction
        (CompanyId, VoucherId, VoucherDetailId, TransDate, FiscalYearId, TransTag, AccountID, AccountIDNew, ContraAccountId, TransactionDate,
         Narration, ExchangeRate, CurrencyID, CountryId, Debit, Credit, ChequeNo, PDC, HoldPayment, VendorId, CustomerId, LastUpdateDate,
         MemberId, MemberShipNo, NatureId, NatureName)
    VALUES
        (@CompanyID, @VoucherId, @DetailId, @TD, @FY, 'RV', @Inc, @Inc, @Recv, @TD,
         @Narr, 0, @Cur, @Cty, 0, @Amt, @ChequeNo, 0, 0, 0, 0, GETDATE(),
         @MemberId, @MemberNo, @NatureId, @NatureName);

    -- Dr received-in account (cash / bank)
    INSERT INTO dbo.Account_Transaction
        (CompanyId, VoucherId, VoucherDetailId, TransDate, FiscalYearId, TransTag, AccountID, AccountIDNew, ContraAccountId, TransactionDate,
         Narration, ExchangeRate, CurrencyID, CountryId, Debit, Credit, ChequeNo, PDC, HoldPayment, VendorId, CustomerId, LastUpdateDate,
         MemberId, MemberShipNo, NatureId, NatureName)
    VALUES
        (@CompanyID, @VoucherId, @DetailId, @TD, @FY, 'RV', @Recv, @Recv, @Inc, @TD,
         @Narr, 0, @Cur, @Cty, @Amt, 0, @ChequeNo, 0, 0, 0, 0, GETDATE(),
         @MemberId, @MemberNo, @NatureId, @NatureName);

    UPDATE dbo.Account_VoucherEMaster
    SET IsPost = 1, FiscalYearId = @FY, MemberId = @MemberId, NatureId = @NatureId
    WHERE VoucherId = @VoucherId AND CONVERT(varchar(20), CompanyId) = @CompanyID;

    RETURN 0;
END
GO

/* ---------------------------------------------------------------- 3. create the receipt voucher (now also posted + tagged) */
ALTER PROCEDURE [dbo].[sp_tb_Member_CreateReceiptVoucher]
(
     @MemberID    varchar(100) = NULL
    ,@MemberFeeID varchar(100) = NULL
    ,@CompanyID   varchar(100) = NULL
    ,@VoucherID   varchar(100) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @VoucherType varchar(100) =
        (SELECT TOP (1) SupportType FROM tb_Member_Payment_Acc_Det
         WHERE MemberFeeID = @MemberFeeID);

    -- Nothing staged for this fee, or not a receipt type: do nothing.
    IF @VoucherType IS NULL OR @VoucherType NOT IN ('3','6')
        RETURN 0;

    DECLARE @own bit = CASE WHEN @@TRANCOUNT = 0 THEN 1 ELSE 0 END;

    BEGIN TRY
        IF @own = 1 BEGIN TRAN;

        DECLARE @FY int, @TD datetime, @MemberIdTag int, @NatureIdTag int;

        SELECT TOP (1) @TD = a.TransDate FROM tb_Member_Payment_Acc_Det a WHERE a.MemberFeeID = @MemberFeeID;

        SELECT TOP 1 @FY = f.FiscalYearId FROM dbo.FiscalYear f
        WHERE CONVERT(varchar(20), f.CompanyID) = @CompanyID AND @TD >= f.StartDate AND @TD < DATEADD(DAY, 1, f.EndDate)
        ORDER BY f.StartDate DESC;

        SELECT @MemberIdTag = f.memberID, @NatureIdTag = f.SupportId FROM tb_member_monthly_fee f WHERE f.memberFeeID = @MemberFeeID;

        INSERT INTO Account_VoucherEMaster
            (TransDate, VoucherDate, AccountIDNew, Narration, CompanyID, SessionID, CountryID,
             VoucherType, IsPost, ExchangeRate, Currencyid, PDC, InvoiceNo, CashBank,
             FiscalYearId, MemberId, NatureId, ChequeNo, ChequeDate)
        SELECT TOP (1)
             IsNULL(REPLACE(CONVERT(varchar(100), GETDATE(), 106), ' ', '-'), ''),
             a.TransDate,
             a.ReceivedInAccount,
             a.Narration,
             @CompanyID, '0', '161', 'RV', '0', '0', '1', NULL, '0', 'Cash',
             @FY, @MemberIdTag, @NatureIdTag, f.ChequeNo, f.ChequeDate
        FROM tb_Member_Payment_Acc_Det a
        JOIN tb_member_monthly_fee f ON f.memberFeeID = a.MemberFeeID
        WHERE a.MemberFeeID = @MemberFeeID
          AND (a.MemberID = @MemberID OR @MemberID = '' OR @MemberID = '0' OR @MemberID IS NULL);

        IF @@ROWCOUNT = 0
            THROW 50001, 'Receipt voucher master was not created: no staged payment row found.', 1;

        SET @VoucherID = CAST(SCOPE_IDENTITY() AS varchar(100));

        INSERT INTO Account_VoucherEDetail
            (VoucherId, AccountIDNew, Narration, Debit, Credit, InventoryID,
             CompanyID, CurrencyId, ExchangeRate, PaymentType, PDC, DEL)
        SELECT
             @VoucherID, a.IncomeAccount, a.Narration, '0', a.Credit, '',
             @CompanyID, '1', '0', 'Cash', NULL,
             '0'
        FROM tb_Member_Payment_Acc_Det a
        WHERE a.MemberFeeID = @MemberFeeID
          AND (a.MemberID = @MemberID OR @MemberID = '' OR @MemberID = '0' OR @MemberID IS NULL);

        UPDATE tb_member_monthly_fee
        SET VoucherID = @VoucherID
        WHERE memberFeeID = @MemberFeeID;

        -- post it: the two ledger lines (Dr received-in, Cr income), tagged with the member and the nature
        DECLARE @VoucherBig bigint = CONVERT(bigint, @VoucherID);
        EXEC dbo.sp_tb_Member_PostReceiptVoucher @VoucherId = @VoucherBig, @CompanyID = @CompanyID;

        IF @own = 1 COMMIT TRAN;
        RETURN 0;
    END TRY
    BEGIN CATCH
        IF @own = 1 AND @@TRANCOUNT > 0 ROLLBACK TRAN;
        THROW;   -- the caller unlocks the receipt and shows the reason
    END CATCH
END
GO

/* ---------------------------------------------------------------- 4. save / save & lock: a failed posting un-locks the receipt (patched copy of the procedures) */
ALTER PROCEDURE [dbo].[sp_tb_member_monthly_fee_ins]
(
     @memberFeeID       varchar(500) = NULL
    ,@AccountID         varchar(500) = NULL
    ,@SupportId         varchar(500) = NULL
    ,@TransType         varchar(500) = NULL
    ,@memberID          varchar(500) = NULL
    ,@FeeSlabID         varchar(500) = NULL
    ,@MonthID           varchar(500) = NULL
    ,@TransDate         varchar(500) = NULL
    ,@ChequeDate        varchar(500) = NULL
    ,@ChequeNo          varchar(500) = NULL
    ,@Credit            varchar(500) = NULL
    ,@Debit             varchar(500) = NULL
    ,@Narration         varchar(500) = NULL
    ,@PostDate          varchar(500) = NULL
    ,@VoucherID         varchar(500) = NULL
    ,@PaymentMode       varchar(100) = NULL
    ,@Locked            varchar(100) = NULL
    ,@CompanyId         varchar(100) = NULL
    ,@Name              varchar(200) = NULL
    ,@Country           varchar(200) = NULL
)
AS
BEGIN
    DECLARE @errornumber int, @errormessage varchar(255), @dbaction varchar(255), @rtn int
    SELECT @dbaction = 'insert'

    EXEC @rtn = sp_tb_member_monthly_fee_chk
          @dbaction     = @dbaction
        , @memberFeeID  = @memberFeeID
        , @AccountID    = @AccountID
        , @TransType    = @TransType
        , @memberID     = @memberID
        , @FeeSlabID    = @FeeSlabID
        , @MonthID      = @MonthID
        , @TransDate    = @TransDate
        , @ChequeDate   = @ChequeDate
        , @ChequeNo     = @ChequeNo
        , @Credit       = @Credit
        , @Debit        = @Debit
        , @Narration    = @Narration
        , @PostDate     = @PostDate
        , @VoucherID    = @VoucherID
        , @Name         = @Name
        , @Country      = @Country

    IF @rtn != 0
    BEGIN
        RETURN @rtn
    END

    BEGIN TRAN

    -- FIX: removed the original's unconditional, unscoped
    -- "DELETE FROM tb_Member_Payment_Acc_Det" (no WHERE clause at all) that
    -- ran here on every single insert for every member. A brand-new record
    -- has no MemberFeeID yet, so there's no logical stale detail row for it
    -- to clean up - this statement never made sense in an insert context and
    -- has been removed entirely rather than guessed at.

    INSERT INTO tb_member_monthly_fee
        (AccountID, TransType, SupportId, memberID, FeeSlabID, MonthID, TransDate,
         ChequeDate, ChequeNo, Credit, Debit, Narration, PostDate, VoucherID,
         PaymentMode, Locked, Name, Country)
    VALUES
        (@AccountID, @TransType, @SupportId, @memberID, @FeeSlabID, @MonthID, @TransDate,
         @ChequeDate, @ChequeNo, @Credit, @Debit, @Narration, @PostDate, @VoucherID,
         @PaymentMode, @Locked, @Name, @Country)

    IF @@ERROR != 0
    BEGIN
        ROLLBACK TRAN;
        THROW 99999, 'An error has occurred inserting data into the table.', 1;
        RETURN 99999
    END
    ELSE
    BEGIN
        COMMIT TRAN
        -- FIX: @@IDENTITY -> SCOPE_IDENTITY()
        SET @memberFeeID = SCOPE_IDENTITY()

        IF @Locked = '1'
        BEGIN
            BEGIN TRY
                EXEC sp_tb_member_InsertInTableForReceiptVoucher @MemberID = @memberID, @memberFeeID = @memberFeeID
                EXEC sp_tb_Member_CreateReceiptVoucher @MemberID = @memberID, @memberFeeID = @memberFeeID, @CompanyID = @CompanyId   -- creates the voucher AND posts it to the ledger
            END TRY
            BEGIN CATCH
                -- a receipt must not stay "locked" without its ledger entry: it goes back to unlocked and the reason is shown
                DECLARE @postErr nvarchar(2000) = ERROR_MESSAGE();
                DELETE FROM tb_Member_Payment_Acc_Det WHERE MemberFeeID = @memberFeeID;
                UPDATE tb_member_monthly_fee SET Locked = '0', VoucherID = '' WHERE memberFeeID = @memberFeeID;
                ;THROW 50010, @postErr, 1;
            END CATCH
        END

        SELECT @memberFeeID
        RETURN 0
    END
END
GO

ALTER PROCEDURE [dbo].[sp_tb_member_monthly_fee_upd]
(
     @memberFeeID       varchar(500) = NULL
    ,@AccountID         varchar(500) = NULL
    ,@TransType         varchar(500) = NULL
    ,@SupportID         varchar(500) = NULL
    ,@memberID          varchar(500) = NULL
    ,@FeeSlabID         varchar(500) = NULL
    ,@MonthID           varchar(500) = NULL
    ,@TransDate         varchar(500) = NULL
    ,@ChequeDate        varchar(500) = NULL
    ,@ChequeNo          varchar(500) = NULL
    ,@Credit            varchar(500) = NULL
    ,@Debit             varchar(500) = NULL
    ,@Narration         varchar(500) = NULL
    ,@PostDate          varchar(500) = NULL
    ,@VoucherID         varchar(500) = NULL
    ,@PaymentMode       varchar(100) = NULL
    ,@Locked            varchar(100) = NULL
    ,@CompanyId         varchar(100) = NULL
)
AS
BEGIN
    DECLARE @errornumber int, @errormessage varchar(255), @dbaction varchar(255), @rtn int
    SELECT @dbaction = 'update'

    EXEC @rtn = sp_tb_member_monthly_fee_chk
          @dbaction     = @dbaction
        , @memberFeeID  = @memberFeeID
        , @AccountID    = @AccountID
        , @TransType    = @TransType
        , @memberID     = @memberID
        , @FeeSlabID    = @FeeSlabID
        , @MonthID      = @MonthID
        , @TransDate    = @TransDate
        , @ChequeDate   = @ChequeDate
        , @ChequeNo     = @ChequeNo
        , @Credit       = @Credit
        , @Debit        = @Debit
        , @Narration    = @Narration
        , @PostDate     = @PostDate
        , @VoucherID    = @VoucherID

    IF @rtn != 0
    BEGIN
        RETURN @rtn
    END

    BEGIN TRAN

    -- FIX: the original deleted from tb_Member_Payment_Acc_Det with NO WHERE
    -- clause at all (wiping the entire table on every update, for every
    -- member). Scoped here to only this fee record's own detail rows, which
    -- is what the surrounding rebuild logic actually seems to intend.
    DELETE FROM tb_Member_Payment_Acc_Det WHERE MemberFeeID = @memberFeeID

    UPDATE tb_member_monthly_fee SET
        AccountID   = @AccountID,
        TransType   = @TransType,
        SupportID   = @SupportID,
        memberID    = @memberID,
        FeeSlabID   = @FeeSlabID,
        MonthID     = @MonthID,
        TransDate   = @TransDate,
        ChequeDate  = @ChequeDate,
        ChequeNo    = @ChequeNo,
        Credit      = @Credit,
        Debit       = @Debit,
        Narration   = @Narration,
        PostDate    = @PostDate,
        VoucherID   = @VoucherID,
        PaymentMode = @PaymentMode,
        Locked      = @Locked
    WHERE memberFeeID = @memberFeeID

    IF @@ERROR != 0
    BEGIN
        ROLLBACK TRAN;
        THROW 99999, 'An error has occurred updating data into the tb_member_monthly_fee', 1;
        RETURN 99999
    END
    ELSE
    BEGIN
        COMMIT TRAN

        IF @Locked = '1'
        BEGIN
            BEGIN TRY
                EXEC sp_tb_member_InsertInTableForReceiptVoucher @MemberID = @memberID, @memberFeeID = @memberFeeID
                EXEC sp_tb_Member_CreateReceiptVoucher @MemberID = @memberID, @memberFeeID = @memberFeeID, @CompanyID = @CompanyID   -- creates the voucher AND posts it to the ledger
            END TRY
            BEGIN CATCH
                -- a receipt must not stay "locked" without its ledger entry: it goes back to unlocked and the reason is shown
                DECLARE @postErr nvarchar(2000) = ERROR_MESSAGE();
                DELETE FROM tb_Member_Payment_Acc_Det WHERE MemberFeeID = @memberFeeID;
                UPDATE tb_member_monthly_fee SET Locked = '0', VoucherID = '' WHERE memberFeeID = @memberFeeID;
                ;THROW 50010, @postErr, 1;
            END CATCH
        END
    END

    RETURN 0
END
GO

/* ---------------------------------------------------------------- 5. Accounts Ledger: member / nature filters (patched copy of AccountLedger) */
ALTER PROCEDURE [dbo].[AccountLedger]
(
    @AccountIDNew       VARCHAR(100)  = NULL,
    @ChequeNo           VARCHAR(100)  = NULL,
    @DateFrom           DATETIME      = NULL,
    @DateTo             DATETIME      = NULL,
    @CompanyId          VARCHAR(50)   = NULL,
    @CountryId          VARCHAR(50)   = NULL,
    @CurrencyCode       VARCHAR(100)  = NULL,
    @SessionID          VARCHAR(100)  = NULL,
    @VoucherType        VARCHAR(100)  = NULL,
    @ActiveFiscalYearID VARCHAR(100)  = NULL,
    @BrokerId           VARCHAR(100)  = NULL,
    @HoldPayment        VARCHAR(100)  = NULL,
    @MemberId           VARCHAR(20)   = NULL,   -- tag filter: member (Account_Transaction.MemberId)
    @NatureId           VARCHAR(20)   = NULL    -- tag filter: nature of the receipt (tb_member_support_mst.SupportId)
)
AS
BEGIN
    SET NOCOUNT ON;

    -- tag filters (member / nature of payment): blank or 0 = no filter. With a tag filter the opening balance only counts the tagged
    -- transactions of the year before the period (the fiscal-year opening balance belongs to the account, not to a member).
    IF ISNULL(@MemberId, '') IN ('', '0') SET @MemberId = NULL;
    IF ISNULL(@NatureId, '') IN ('', '0') SET @NatureId = NULL;
    DECLARE @TagOn bit = CASE WHEN @MemberId IS NOT NULL OR @NatureId IS NOT NULL THEN 1 ELSE 0 END;
 
    /*------------------------------------------------------------------
      1. Default & normalise date range
         FIX: normalise to exact datetime boundaries once here so that
         no CONVERT(DATE, column) is ever needed in WHERE clauses,
         keeping every filter sargable.
    ------------------------------------------------------------------*/
    IF @DateFrom IS NULL SET @DateFrom = '2000-01-01';
    IF @DateTo   IS NULL SET @DateTo   = CONVERT(VARCHAR, GETDATE(), 23);  -- today as date string
 
    -- Normalise to day boundaries (same intent as original string concat)
    SET @DateFrom = CAST(CAST(@DateFrom AS DATE) AS DATETIME);              -- 00:00:00.000
    SET @DateTo   = DATEADD(MILLISECOND, -3,
                        DATEADD(DAY, 1,
                            CAST(CAST(@DateTo AS DATE) AS DATETIME)));      -- 23:59:59.997
 
    /*------------------------------------------------------------------
      2. Session-scoped temp table (replaces @MyTable2 table variable).
         Table variable has no statistics and causes poor cardinality
         estimates when the row count is large; a #temp table gets stats
         and can be indexed.
         Schema is identical to original @MyTable2.
    ------------------------------------------------------------------*/
    IF OBJECT_ID('tempdb..#Ledger') IS NOT NULL DROP TABLE #Ledger;
 
    CREATE TABLE #Ledger
        (
            RowID            INT            IDENTITY(1,1),
            AccountIdNew     VARCHAR(50),        -- was VARCHAR(14); AccountID can vary
            AccountTitle     VARCHAR(2000),
            BrokerName       VARCHAR(500),       -- was VARCHAR(100); SupplierName may be longer
            TransactionDate  DATETIME,
            VoucherDate      DATETIME,
            Narration        VARCHAR(4000),
            Debit            DECIMAL(18,4),
            Credit           DECIMAL(18,4),
            ChequeNumber     NVARCHAR(4000),
            MasterAccount    NVARCHAR(4000),
            VoucherIDNType   VARCHAR(200),       -- was VARCHAR(100); TransTag+'-'+VoucherId can exceed 100
            VoucherID        VARCHAR(100),
            VoucherNature    VARCHAR(500),       -- was VARCHAR(100); VoucherNature text can be long
            NatureOfPayment  VARCHAR(200),       -- was VARCHAR(100)
            IsAdvancePayment VARCHAR(200),       -- was VARCHAR(100)
            GIRNumber        VARCHAR(MAX),       -- was VARCHAR(100); STRING_AGG of InventoryIds is unbounded
            PONumber         VARCHAR(MAX),       -- was VARCHAR(100); STRING_AGG of PONos is unbounded
            InvoiceId        VARCHAR(200),       -- was VARCHAR(100); COALESCE of two ID columns
            VoucherType      VARCHAR(200),       -- was VARCHAR(100); TransTag source may exceed 100
            VoucherIDForOrder VARCHAR(200),      -- was VARCHAR(100); AccountTransactionId
            VoucherDetailID  VARCHAR(200),       -- was VARCHAR(100); VoucherDetailId
            TransTag         VARCHAR(1000),
            CurrencyCode     VARCHAR(100),
            HoldPayments     VARCHAR(100),
            ContraAccountId  VARCHAR(2000),      -- was VARCHAR(100); stores AccountTitle from Account_Master1
            AdvanceID        VARCHAR(200),       -- was VARCHAR(100)
            DebitNoteID      VARCHAR(100),
            CreditNoteID     VARCHAR(100),
            NarrationRDLC    VARCHAR(4000),
            CONSTRAINT PK_Ledger PRIMARY KEY CLUSTERED (RowID)
        );
 
    /*------------------------------------------------------------------
      3. Pre-aggregate PO numbers and GR numbers once.
         Same CTEs as original ? extracted here so they run once and
         feed both the temp-table insert below without re-execution.
    ------------------------------------------------------------------*/
    IF OBJECT_ID('tempdb..#POAgg') IS NOT NULL DROP TABLE #POAgg;
    IF OBJECT_ID('tempdb..#GRAgg') IS NOT NULL DROP TABLE #GRAgg;
 
    SELECT VoucherID,
           STRING_AGG(PONo, ', ') AS PONo
    INTO   #POAgg
    FROM (
        SELECT DISTINCT VoucherID, PONo
        FROM   Account_Transaction
        WHERE  ISNULL(PONo, 0) > 0
    ) x
    GROUP BY VoucherID;
 
    SELECT VoucherID,
           STRING_AGG(InventoryId, ', ') AS InventoryId
    INTO   #GRAgg
    FROM (
        SELECT DISTINCT VoucherID, InventoryId
        FROM   Account_Transaction
        WHERE  ISNULL(InventoryId, 0) > 0
    ) x
    GROUP BY VoucherID;
 
    /*------------------------------------------------------------------
      4. Opening Balance row
         FIX: correlated EXISTS replaced with a pre-date CTE join so
         Account_VoucherEMaster is scanned once; date comparison is on
         the raw column value (sargable).
    ------------------------------------------------------------------*/
    -- Opening balances are per fiscal year (FiscalYearOB.FiscalYearId): use the fiscal year that holds @DateFrom and only the
    -- transactions of that year before @DateFrom (not every earlier year, not every year's opening balance).
    DECLARE @FYId int, @FYFrom datetime;
    SET @FYId = CASE WHEN LTRIM(RTRIM(ISNULL(@ActiveFiscalYearID, ''))) NOT LIKE '%[^0-9]%' AND LTRIM(RTRIM(ISNULL(@ActiveFiscalYearID, ''))) <> '' THEN CONVERT(int, LTRIM(RTRIM(@ActiveFiscalYearID))) END;
    IF NOT EXISTS (SELECT 1 FROM FiscalYear f WHERE f.FiscalYearId = @FYId AND f.CompanyID = @CompanyId) SET @FYId = NULL;
    IF @FYId IS NULL
        SELECT TOP 1 @FYId = f.FiscalYearId FROM FiscalYear f
        WHERE f.CompanyID = @CompanyId AND @DateFrom >= f.StartDate AND @DateFrom < DATEADD(DAY, 1, f.EndDate)
        ORDER BY f.StartDate DESC;
    SELECT @FYFrom = StartDate FROM FiscalYear WHERE FiscalYearId = @FYId AND CompanyID = @CompanyId;

    ;WITH PreDateVouchers AS
    (
        SELECT VoucherId
        FROM   Account_VoucherEMaster
        WHERE  COALESCE(ChequeDate, VoucherDate) < @DateFrom   -- sargable
          AND (@FYFrom IS NULL OR COALESCE(ChequeDate, VoucherDate) >= @FYFrom)
    )
    INSERT INTO #Ledger
    (
        TransactionDate, VoucherDate, VoucherType, VoucherIDNType,
        VoucherID, VoucherNature, NatureOfPayment, IsAdvancePayment,
        GIRNumber, PONumber, InvoiceId, VoucherIDForOrder, VoucherDetailID,
        AccountTitle, ChequeNumber, AccountIdNew, Narration,
        Debit, Credit,
        BrokerName, HoldPayments, ContraAccountId,
        AdvanceID, DebitNoteID, CreditNoteID, NarrationRDLC
    )
    SELECT
        TransactionDate  = DATEADD(DAY, -1, @DateFrom),
        VoucherDate      = @DateFrom,
        VoucherType      = 'OB',
        VoucherIDNType   = '',
        VoucherID        = '',
        VoucherNature    = '',
        NatureOfPayment  = '',
        IsAdvancePayment = '',
        GIRNumber        = '',
        PONumber         = '',
        InvoiceId        = '',
        VoucherIDForOrder= '',
        VoucherDetailID  = '',
        am.AccountTitle,
        ChequeNumber     = '',
        AccountIDNew     = am.AccountID,
        Narration        = 'Opening Balance',
        Debit            = ISNULL(SUM(a.Debit),  0) + ISNULL(fy.Debit,  0),
        Credit           = ISNULL(SUM(a.Credit), 0) + ISNULL(fy.Credit, 0),
        BrokerName       = '',
        HoldPayments     = '',
        ContraAccountId  = '',
        AdvanceID        = '',
        DebitNoteID      = '0',
        CreditNoteID     = '0',
        NarrationRDLC    = ''
    FROM Account_Master1 am
    LEFT JOIN Account_Transaction a
           ON  am.AccountID    = a.AccountIDNew
           AND a.CompanyId     = @CompanyId
           AND a.VoucherID    IN (SELECT VoucherId FROM PreDateVouchers)  -- CTE, not correlated
           AND (@MemberId IS NULL OR a.MemberId = CONVERT(int, @MemberId))
           AND (@NatureId IS NULL OR a.NatureId = CONVERT(int, @NatureId))
    LEFT JOIN FiscalYearOB fy
           ON  fy.AccountID    = am.AccountID
           AND fy.FiscalYearId = @FYId
           AND @TagOn = 0
           AND fy.CompanyID    = am.CompanyID
    WHERE  am.AccountID = @AccountIDNew
    GROUP BY
        am.AccountID,
        am.AccountTitle,
        fy.Debit,
        fy.Credit;
 
    /*------------------------------------------------------------------
      5. Transaction rows for the requested date range
         FIX: date filter on raw COALESCE column vs pre-normalised
         params ? sargable, no CONVERT(DATE, ...) on the column.
         All original joins, filters, and columns preserved exactly.
    ------------------------------------------------------------------*/
    INSERT INTO #Ledger
    (
        TransactionDate, VoucherDate, VoucherType, VoucherIDNType,
        VoucherID, VoucherNature, NatureOfPayment, IsAdvancePayment,
        GIRNumber, PONumber, InvoiceId, VoucherIDForOrder, VoucherDetailID,
        AccountTitle, ChequeNumber, AccountIdNew, Narration,
        Debit, Credit,
        BrokerName, HoldPayments, ContraAccountId,
        AdvanceID, DebitNoteID, CreditNoteID, NarrationRDLC
    )
    SELECT
        TransactionDate  = f.VoucherDate,
        VoucherDate      = COALESCE(f.ChequeDate, f.VoucherDate),
        VoucherType      = t.TransTag,
        VoucherIDNType   = ISNULL(t.TransTag, '') + '-' + CONVERT(VARCHAR(100), t.VoucherId),
        VoucherID        = CONVERT(VARCHAR(100), t.VoucherId),
        VoucherNature    = g.VoucherNature,
        NatureOfPayment  = f.NatureOfPayment,
        IsAdvancePayment = f.IsAdvancePayment,
        GIRNumber        = gr.InventoryId,
        PONumber         = po.PONo,
        InvoiceId        = COALESCE(CONVERT(VARCHAR(100), t.InvoiceId),
                                    CONVERT(VARCHAR(100), t.SaleInvoiceID)),
        VoucherIDForOrder= t.AccountTransactionId,
        VoucherDetailID  = t.VoucherDetailId,
        AccountTitle     = a.AccountTitle,
        ChequeNumber     = ISNULL(t.ChequeNo, t.InvoiceNo),
        AccountIDNew     = t.AccountIDNew,
        Narration        = t.Narration,
        Debit            = t.Debit,
        Credit           = t.Credit,
        BrokerName       = d.SupplierName,
        HoldPayments     = CASE WHEN t.HoldPayment = '1' THEN 'Marked Hold' ELSE '' END,
        ContraAccountId  = ISNULL(e.AccountTitle, ''),
        AdvanceID        = t.AdvanceID,
        DebitNoteID      = ISNULL(f.DebitNoteId,  0),
        CreditNoteID     = ISNULL(f.CreditNoteId, 0),
        NarrationRDLC    = ''
    FROM Account_Transaction t
    INNER JOIN Account_Master1 a
           ON  t.AccountIDNew  = a.AccountId
           AND t.CompanyID     = a.CompanyId
    LEFT  JOIN Account_VoucherEMaster f
           ON  f.CompanyId     = t.CompanyId
           AND f.VoucherId     = t.VoucherId
    LEFT  JOIN Suppliers d
           ON  d.SupplierID    = t.BrokerID
    LEFT  JOIN Account_Master1 e
           ON  t.ContraAccountId = e.AccountId
           AND t.CompanyID       = e.CompanyId
    LEFT  JOIN Account_VoucherENature g
           ON  g.VoucherNatureId = f.NatureOfPayment
    LEFT  JOIN #POAgg po
           ON  po.VoucherID    = t.VoucherId
    LEFT  JOIN #GRAgg gr
           ON  gr.VoucherID    = t.VoucherId
    WHERE  t.AccountIDNew  = @AccountIDNew
      AND  t.CompanyId     = @CompanyId
      AND  COALESCE(f.ChequeDate, f.VoucherDate) >= @DateFrom   -- sargable
      AND  COALESCE(f.ChequeDate, f.VoucherDate) <= @DateTo     -- sargable
      AND  (t.BrokerID     = @BrokerId     OR @BrokerId     IS NULL OR @BrokerId     IN ('', '0'))
      AND  (t.HoldPayment  = @HoldPayment  OR @HoldPayment  IS NULL OR @HoldPayment  IN ('', '0'))
      AND  (@MemberId IS NULL OR t.MemberId = CONVERT(int, @MemberId))
      AND  (@NatureId IS NULL OR t.NatureId = CONVERT(int, @NatureId))
    ORDER BY
        COALESCE(f.ChequeDate, f.VoucherDate),
        t.VoucherId,
        t.AccountTransactionId;
 
    /*------------------------------------------------------------------
      6. Running total + final result set
         FIX: correlated subquery (re-runs per row) replaced with a
         window function SUM OVER ? O(n) instead of O(n?).
         All original output columns, Narration bold logic,
         RunningBalanceType CASE, and ORDER BY preserved exactly.
    ------------------------------------------------------------------*/
    ;WITH RunningCTE AS
    (
        SELECT
            RowID,
            SUM(ISNULL(Debit - Credit, 0)) OVER (
                ORDER BY     RowID
                ROWS BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW
            ) AS RunningTotal
        FROM #Ledger
    )
    SELECT
        a.RowID,
        a.VoucherType,
        a.AccountIdNew,
        a.AccountTitle,
        a.TransactionDate,
        a.VoucherDate,
        Narration        = CASE
                               WHEN a.Narration = 'Opening Balance'
                               THEN '<b>' + a.Narration + '</b>'
                               ELSE a.Narration
                           END,
        NarrationRDLC    = a.NarrationRDLC,
        a.Debit,
        a.Credit,
        a.ChequeNumber,
        a.VoucherIDNType,
        a.VoucherID,
        a.VoucherNature,
        a.NatureOfPayment,
        a.IsAdvancePayment,
        a.GIRNumber,
        a.PONumber,
        InvoiceID        = ISNULL(a.InvoiceId, 0),
        a.VoucherIDForOrder,
        a.VoucherDetailID,
        a.BrokerName,
        a.HoldPayments,
        a.ContraAccountId,
        AdvanceID        = ISNULL(a.AdvanceID, 0),
        a.DebitNoteID,
        a.CreditNoteID,
        RunningBalanceType =
            CASE
                WHEN (a.AccountIdNew LIKE '1%'
                   OR a.AccountIdNew LIKE '2%'
                   OR a.AccountIdNew LIKE '4%'
                   OR a.AccountIdNew LIKE '5%')
                 AND r.RunningTotal <  0 THEN 'Cr'
                WHEN (a.AccountIdNew LIKE '1%'
                   OR a.AccountIdNew LIKE '2%'
                   OR a.AccountIdNew LIKE '4%'
                   OR a.AccountIdNew LIKE '5%')
                 AND r.RunningTotal >= 0 THEN 'Dr'
            END,
        RunningBalance   = ABS(r.RunningTotal)
    FROM  #Ledger a
    INNER JOIN RunningCTE r ON a.RowID = r.RowID
    WHERE a.RowID > 0
    ORDER BY
        a.VoucherDate,
        a.VoucherID,
        a.VoucherIDForOrder;
 
    /*------------------------------------------------------------------
      7. Cleanup
    ------------------------------------------------------------------*/
    DROP TABLE IF EXISTS #Ledger;
    DROP TABLE IF EXISTS #POAgg;
    DROP TABLE IF EXISTS #GRAgg;
 
END
GO

/* ---------------------------------------------------------------- 6. tag the receipts that are already in the ledger (old vouchers) */
UPDATE t
SET t.MemberId = f.memberID, t.MemberShipNo = mm.MemberShipNo, t.NatureId = s.SupportId, t.NatureName = s.SupportName
FROM dbo.Account_Transaction t
JOIN dbo.Account_VoucherEMaster v ON v.VoucherId = t.VoucherId AND v.VoucherType = 'RV'
JOIN dbo.tb_member_monthly_fee f ON f.VoucherID = CONVERT(varchar(30), t.VoucherId) AND f.Credit > 0
LEFT JOIN dbo.tb_member_mst mm ON mm.memberId = f.memberID
LEFT JOIN dbo.tb_member_support_mst s ON s.SupportType = f.TransType AND s.SupportId = f.SupportId
WHERE t.MemberId IS NULL AND t.NatureId IS NULL;

UPDATE v
SET v.MemberId = f.memberID, v.NatureId = s.SupportId
FROM dbo.Account_VoucherEMaster v
JOIN dbo.tb_member_monthly_fee f ON f.VoucherID = CONVERT(varchar(30), v.VoucherId) AND f.Credit > 0
LEFT JOIN dbo.tb_member_support_mst s ON s.SupportType = f.TransType AND s.SupportId = f.SupportId
WHERE v.VoucherType = 'RV' AND v.MemberId IS NULL AND v.NatureId IS NULL;
GO

/* ---------------------------------------------------------------- 7. post the receipts that were locked before this change and never reached the ledger */
DECLARE @v bigint, @co varchar(100), @ok int = 0, @bad int = 0;
DECLARE c CURSOR LOCAL FAST_FORWARD FOR
    SELECT v.VoucherId, CONVERT(varchar(20), v.CompanyId)
    FROM dbo.Account_VoucherEMaster v
    JOIN dbo.tb_member_monthly_fee f ON f.VoucherID = CONVERT(varchar(30), v.VoucherId)
    WHERE f.Locked = '1' AND f.Credit > 0 AND v.VoucherType = 'RV'
      AND NOT EXISTS (SELECT 1 FROM dbo.Account_Transaction t WHERE t.VoucherId = v.VoucherId);
OPEN c;
FETCH NEXT FROM c INTO @v, @co;
WHILE @@FETCH_STATUS = 0
BEGIN
    BEGIN TRY
        EXEC dbo.sp_tb_Member_PostReceiptVoucher @VoucherId = @v, @CompanyID = @co;
        SET @ok = @ok + 1;
    END TRY
    BEGIN CATCH
        SET @bad = @bad + 1;
        PRINT 'Voucher ' + CONVERT(varchar(30), @v) + ' NOT posted: ' + ERROR_MESSAGE();
    END CATCH
    FETCH NEXT FROM c INTO @v, @co;
END
CLOSE c; DEALLOCATE c;
PRINT 'Old locked receipts posted to the ledger: ' + CONVERT(varchar(10), @ok) + ', could not be posted: ' + CONVERT(varchar(10), @bad);
GO

/* ---------------------------------------------------------------- check */
SELECT 'locked receipts with a voucher' AS k, COUNT(*) AS n FROM dbo.tb_member_monthly_fee f
  JOIN dbo.Account_VoucherEMaster v ON CONVERT(varchar(30), v.VoucherId) = f.VoucherID WHERE f.Locked = '1' AND f.Credit > 0
UNION ALL SELECT '  of them in the ledger (Account_Transaction)', COUNT(DISTINCT f.memberFeeID) FROM dbo.tb_member_monthly_fee f
  JOIN dbo.Account_Transaction t ON CONVERT(varchar(30), t.VoucherId) = f.VoucherID WHERE f.Locked = '1' AND f.Credit > 0
UNION ALL SELECT 'ledger lines carrying a member / nature tag', COUNT(*) FROM dbo.Account_Transaction WHERE NatureId IS NOT NULL
UNION ALL SELECT 'locked receipts with NO voucher (old, not touched)', COUNT(*) FROM dbo.tb_member_monthly_fee f
  WHERE f.Locked = '1' AND f.Credit > 0 AND NOT EXISTS (SELECT 1 FROM dbo.Account_VoucherEMaster v WHERE CONVERT(varchar(30), v.VoucherId) = f.VoucherID);
GO

SET NOEXEC OFF;
GO



/* ################################################################
   PART: 17 Member Ledger voucher status   (source file: member_ledger_status.sql)
   ################################################################ */
/* ==========================================================================
   Member Ledger: voucher / posted-to-ledger status of every receipt row
   Run once on the website database (KSVJClone). Safe to run again.
   sp_tb_member_fee_voucher_status returns, for the receipts of one member that have a voucher: the voucher, its type, IsPost and the
   number of ledger lines (Account_Transaction). The Member Ledger shows "Posted to ledger" when there are ledger lines.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.sp_tb_member_fee_voucher_status', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_tb_member_fee_voucher_status AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_tb_member_fee_voucher_status
(
     @MemberID  varchar(100)
    ,@CompanyID varchar(100) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT DISTINCT
           VoucherID   = f.VoucherID
         , VoucherType = v.VoucherType
         , IsPost      = ISNULL(v.IsPost, 0)
         , LedgerLines = (SELECT COUNT(*) FROM dbo.Account_Transaction t WHERE t.VoucherId = v.VoucherId)
    FROM dbo.tb_member_monthly_fee f
    JOIN dbo.Account_VoucherEMaster v ON CONVERT(varchar(30), v.VoucherId) = f.VoucherID
    WHERE f.memberID = @MemberID
      AND f.Credit > 0
      AND ISNULL(f.VoucherID, '') NOT IN ('', '0')
      AND (@CompanyID IS NULL OR @CompanyID = '' OR CONVERT(varchar(20), v.CompanyId) = @CompanyID);
END
GO

EXEC dbo.sp_tb_member_fee_voucher_status @MemberID = '31', @CompanyID = '1';
GO

SET NOEXEC OFF;
GO


/* ################################################################
   PART: 18 Dashboard donation insights   (source file: dashboard_donations.sql)
   ################################################################ */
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



/* ################################################################
   PART: 19 Group Ledger   (source file: group_ledger.sql)
   ################################################################ */
/* ==========================================================================
   Group Ledger (Accounts menu, after Accounts Ledger)
   Run once on the website database (KSVJClone). Safe to run again.
   sp_GroupLedger_groups lists the group (head) accounts to choose from, main accounts first.
   sp_GroupLedger_accounts lists the posting accounts (@GroupId empty = the whole chart) (IsHeadAccount = 'N') under a group account, at any depth,
   that have an opening balance in the fiscal year or any transaction. The page then builds the ledger of
   each one (AccountLedger) and shows them grouped, with a total per account and a grand total.
   Menu entry: given to the roles that have the Accounts Ledger menu.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.sp_GroupLedger_accounts', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_GroupLedger_accounts AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_GroupLedger_accounts
(
    @CompanyId     varchar(50),
    @GroupId       varchar(100),
    @FiscalYearId  varchar(50) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH Tree AS
    (
        SELECT a.AccountID, a.AccountTitle, a.IsHeadAccount, 0 AS Lvl
        FROM dbo.Account_Master1 a
        WHERE CONVERT(varchar(50), a.CompanyID) = @CompanyId
          AND (CONVERT(varchar(100), a.AccountID) = @GroupId OR (ISNULL(@GroupId, '') IN ('', '0') AND a.IsChildOf IS NULL))     -- no group = the whole chart (the main accounts)
        UNION ALL
        SELECT c.AccountID, c.AccountTitle, c.IsHeadAccount, t.Lvl + 1
        FROM dbo.Account_Master1 c
        JOIN Tree t ON CONVERT(varchar(100), c.IsChildOf) = CONVERT(varchar(100), t.AccountID)
        WHERE CONVERT(varchar(50), c.CompanyID) = @CompanyId AND t.Lvl < 10
    )
    SELECT AccountID = CONVERT(varchar(100), t.AccountID), t.AccountTitle
    FROM Tree t
    WHERE t.IsHeadAccount = 'N'
      AND ( EXISTS (SELECT 1 FROM dbo.Account_Transaction x
                    WHERE CONVERT(varchar(100), x.AccountIDNew) = CONVERT(varchar(100), t.AccountID)
                      AND CONVERT(varchar(50), x.CompanyID) = @CompanyId)
         OR EXISTS (SELECT 1 FROM dbo.FiscalYearOB o
                    WHERE CONVERT(varchar(100), o.AccountID) = CONVERT(varchar(100), t.AccountID)
                      AND CONVERT(varchar(50), o.CompanyID) = @CompanyId
                      AND (@FiscalYearId IS NULL OR @FiscalYearId = '' OR CONVERT(varchar(50), o.FiscalYearId) = @FiscalYearId)
                      AND (ISNULL(o.Debit, 0) <> 0 OR ISNULL(o.Credit, 0) <> 0)) )
    ORDER BY t.AccountID;
END
GO

/* ---- the group accounts to choose from: every head account, main accounts (level 1: Assets, Liabilities, Capital, Revenue, Expenses) first ---- */
IF OBJECT_ID('dbo.sp_GroupLedger_groups', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_GroupLedger_groups AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_GroupLedger_groups
(
    @CompanyId varchar(50)
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT AccountID = CONVERT(varchar(100), a.AccountID), a.AccountTitle, TotLevel = ISNULL(a.TotLevel, 1)
    FROM dbo.Account_Master1 a
    WHERE CONVERT(varchar(50), a.CompanyID) = @CompanyId AND a.IsHeadAccount = 'Y'
    ORDER BY a.AccountID;
END
GO

/* ---- menu entry (same roles as Accounts Ledger) ---- */
IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'AccountsLedger.aspx')
    RAISERROR('AccountsLedger.aspx not found in User_RoleAccessMaster - menu entry NOT added (run reports_ksvj.sql first).', 16, 1)
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT 'Group Ledger', 'GroupLedger.aspx', '', '', '', s.GroupName, ISNULL(s.Sort, 0) + 1, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = 'AccountsLedger.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = 'GroupLedger.aspx' AND x.CompanyID = s.CompanyID);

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
    JOIN dbo.User_RoleAccessMaster s ON s.ForMenu = ''AccountsLedger.aspx'' AND s.CompanyID = n.CompanyID
    JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = s.RoleAccessMasterId
    WHERE n.ForMenu = ''GroupLedger.aspx''
      AND d.RoleId <> 15
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql;
END
GO

-- check
SELECT m.ForMenu, m.MenuName, m.GroupName, m.CompanyID, COUNT(d.RoleId) AS Roles
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu IN ('GroupLedger.aspx', 'AccountsLedger.aspx')
GROUP BY m.ForMenu, m.MenuName, m.GroupName, m.CompanyID;
GO
EXEC dbo.sp_GroupLedger_accounts @CompanyId = '1', @GroupId = '1101', @FiscalYearId = NULL;
GO

SET NOEXEC OFF;
GO


/* ################################################################
   PART: 20 Dashboard member insights   (source file: dashboard_members.sql)
   ################################################################ */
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





/* ################################################################
   PART: 21 Members backup (all data)   (source file: member_backup.sql)
   ################################################################ */
/* ==========================================================================
   Members List Detail -> "Backup (all data)": every member with wives, children, education, profession,
   living history and documents (one Excel workbook, one sheet per result set).
   Run once on the website database (KSVJClone). Safe to run again.
   sp_Member_Backup @CompanyID, @Status ('' = all, '0' active, '1' inactive), @DughterOfJamat ('' = all, 0 Member, 1 DOJ, 2 Overseas)
   returns 8 result sets, all for the same selected members (not deleted):
     1 Members  2 Wives  3 Children  4 Education  5 Professional  6 Living history  7 Documents  8 Donation history
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.sp_Member_Backup', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Member_Backup AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Member_Backup
(
    @CompanyID       varchar(50),
    @Status          varchar(10) = '',
    @DughterOfJamat  varchar(10) = ''
)
AS
BEGIN
    SET NOCOUNT ON;

    CREATE TABLE #M (memberId int PRIMARY KEY);

    INSERT #M (memberId)
    SELECT m.memberId
    FROM dbo.tb_member_mst m
    WHERE CONVERT(varchar(50), m.CompanyID) = @CompanyID AND ISNULL(m.Del, 0) = 0
      AND (ISNULL(@Status, '') = '' OR CONVERT(varchar(10), m.Status) = @Status)
      AND (ISNULL(@DughterOfJamat, '') = '' OR CONVERT(varchar(10), m.DughterOfJamat) = @DughterOfJamat);

    -- 1 Members
    SELECT [Membership No] = m.MemberShipNo, [Photo] = m.PicPath, [Title] = m.MemberTitle, [Name] = m.MemberName, [Father Name] = m.MemberFatherName
         , [Father Membership No] = fm.MemberShipNo
         , [Type] = CASE m.DughterOfJamat WHEN 0 THEN 'Member' WHEN 1 THEN 'DOJ' WHEN 2 THEN 'Overseas' ELSE '' END
         , [Family (cast)] = fam.FamilyName
         , [Gender] = CASE WHEN CONVERT(varchar(5), m.Gender) = '0' THEN 'Male' ELSE 'Female' END
         , [Date of Birth] = CONVERT(varchar(11), m.DOB, 106)
         , [Age] = CASE WHEN m.DOB IS NULL THEN '' ELSE CONVERT(varchar(5), DATEDIFF(YEAR, m.DOB, GETDATE()) - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, m.DOB, GETDATE()), m.DOB) > GETDATE() THEN 1 ELSE 0 END) END
         , [Marital Status] = CASE CONVERT(varchar(5), m.MaritalStatus) WHEN '0' THEN 'Single' WHEN '1' THEN 'Married' WHEN '2' THEN 'Divorced' WHEN '3' THEN 'Widowed' ELSE '' END
         , [Blood Group] = bg.BloodGroup
         , [CNIC] = m.CNICNo, [Cell No] = m.CellNo, [Email] = m.EmailID, [Emergency Contact] = m.EmergencyContactNo
         , [Postal Address] = m.PostalAddress, [Current Address] = m.CurrentAddress, [Current City] = m.CurrentCity, [Current Country] = m.CurrentCountry
         , [Territory] = m.Territory
         , [Status] = CASE WHEN CONVERT(varchar(5), m.Status) = '0' THEN 'Active' ELSE 'Inactive' END
         , [Membership Date] = CONVERT(varchar(11), m.MemberShipDt, 106)
         , [Registered On] = CONVERT(varchar(11), m.TransDate, 106)
         , [Death On] = CONVERT(varchar(11), m.DeathOn, 106), [Grave Number] = m.GraveNumber
         , [Age 18 Date] = CONVERT(varchar(11), m.Age18Dt, 106)
         , [Highest Education] = (SELECT TOP 1 h.HighestQualification FROM dbo.tb_member_edu_det e JOIN dbo.tb_member_education_HQ h ON h.HQID = e.HighestQualificationID
                                  WHERE e.MemberID = m.memberId AND e.MemberWifeID IS NULL AND e.MemberChildId IS NULL ORDER BY e.MemberEduID DESC)
         , [Profession] = (SELECT TOP 1 ISNULL(p.CurrentProfession, '') + CASE WHEN ISNULL(p.CurrentPosition, '') = '' THEN '' ELSE ' - ' + p.CurrentPosition END + CASE WHEN ISNULL(p.CompanyName, '') = '' THEN '' ELSE ' (' + p.CompanyName + ')' END
                           FROM dbo.tb_member_professional_det p WHERE p.MemberID = m.memberId AND p.MemberWifeID IS NULL AND p.MemberChildID IS NULL ORDER BY p.MemberProID DESC)
         , [Wives] = (SELECT COUNT(*) FROM dbo.tb_member_wife_det w WHERE w.memberId = m.memberId AND ISNULL(w.Del, 0) = 0)
         , [Children] = (SELECT COUNT(*) FROM dbo.tb_member_child_det c WHERE c.memberId = m.memberId)
         , [Monthly Fee Balance] = CONVERT(numeric(18, 2), ISNULL((SELECT SUM(f.Debit) - SUM(f.Credit) FROM dbo.tb_member_monthly_fee f WHERE f.MemberID = m.memberId AND f.SupportID = 21 AND f.Locked = 1), 0))
         , [Remarks] = m.Remarks
    FROM #M s
    JOIN dbo.tb_member_mst m ON m.memberId = s.memberId
    LEFT JOIN dbo.tb_member_family_mst fam ON fam.FamilyID = m.FamilyID
    LEFT JOIN dbo.tb_member_BloodGroup bg ON bg.BloodGroupID = m.BloodGroupID
    LEFT JOIN dbo.tb_member_mst fm ON fm.memberId = m.FatherMemberID AND fm.CompanyID = m.CompanyID
    ORDER BY fam.FamilyName, m.MemberShipNo;

    -- 2 Wives
    SELECT [Membership No] = m.MemberShipNo, [Member] = m.MemberName
         , [Photo] = w.PicPath, [Wife Name] = w.WifeName, [Marriage Date] = CONVERT(varchar(11), w.MarriageDt, 106)
         , [Wife Father] = w.WifeFatherName, [Father Is Member] = CASE WHEN CONVERT(varchar(5), w.IsFatherMember) IN ('1', 'True') THEN 'Yes' ELSE 'No' END
         , [Cell No] = w.CellNo, [Email] = w.EmailID, [CNIC] = w.CNICNo
         , [Date of Birth] = CONVERT(varchar(11), w.DOB, 106)
         , [Gender] = CASE WHEN CONVERT(varchar(5), w.Gender) = '1' THEN 'Female' ELSE 'Male' END
         , [Blood Group] = bg.BloodGroup
         , [Marital Status] = CASE CONVERT(varchar(5), w.MaritalStatus) WHEN '0' THEN 'Single' WHEN '1' THEN 'Married' WHEN '2' THEN 'Divorced' WHEN '3' THEN 'Widowed' ELSE '' END
         , [Education] = h.HighestQualification
         , [Death On] = CONVERT(varchar(11), w.DeathOn, 106), [Grave Number] = w.GraveNumber
    FROM #M s
    JOIN dbo.tb_member_mst m ON m.memberId = s.memberId
    JOIN dbo.tb_member_wife_det w ON w.memberId = m.memberId AND ISNULL(w.Del, 0) = 0
    LEFT JOIN dbo.tb_member_BloodGroup bg ON bg.BloodGroupID = w.BloodGroupID
    LEFT JOIN dbo.tb_member_education_HQ h ON h.HQID = w.EducationId
    ORDER BY m.MemberShipNo, w.memberwifeId;

    -- 3 Children
    SELECT [Membership No] = m.MemberShipNo, [Member] = m.MemberName
         , [Photo] = c.PicPath, [Child Name] = c.ChildName, [Mother] = w.WifeName
         , [Gender] = CASE WHEN CONVERT(varchar(5), c.Gender) = '0' THEN 'Male' ELSE 'Female' END
         , [Date of Birth] = CONVERT(varchar(11), c.DOB, 106)
         , [Age] = CASE WHEN c.DOB IS NULL THEN '' ELSE CONVERT(varchar(5), DATEDIFF(YEAR, c.DOB, GETDATE()) - CASE WHEN DATEADD(YEAR, DATEDIFF(YEAR, c.DOB, GETDATE()), c.DOB) > GETDATE() THEN 1 ELSE 0 END) END
         , [Blood Group] = bg.BloodGroup, [CNIC] = c.CNICNo, [B-Form No] = c.BFormNo
         , [Marital Status] = CASE CONVERT(varchar(5), c.MaritalStatus) WHEN '0' THEN 'Single' WHEN '1' THEN 'Married' WHEN '2' THEN 'Divorced' WHEN '3' THEN 'Widowed' ELSE '' END
         , [Education] = h.HighestQualification
         , [Own Membership No] = cm.MemberShipNo
         , [Age 18 Date] = CONVERT(varchar(11), c.Age18Dt, 106)
         , [Death On] = CONVERT(varchar(11), c.DeathOn, 106), [Grave Number] = c.GraveNumber
    FROM #M s
    JOIN dbo.tb_member_mst m ON m.memberId = s.memberId
    JOIN dbo.tb_member_child_det c ON c.memberId = m.memberId
    LEFT JOIN dbo.tb_member_wife_det w ON w.memberwifeId = c.memberwifeId
    LEFT JOIN dbo.tb_member_BloodGroup bg ON bg.BloodGroupID = c.BloodGroupID
    LEFT JOIN dbo.tb_member_education_HQ h ON h.HQID = c.EducationID
    LEFT JOIN dbo.tb_member_mst cm ON cm.memberId = c.MemberIDAlot
    ORDER BY m.MemberShipNo, c.memberChildId;

    -- 4 Education (of the member, the wives and the children)
    SELECT [Membership No] = m.MemberShipNo, [Member] = m.MemberName
         , [Person] = CASE WHEN e.MemberChildId IS NOT NULL THEN 'Child' WHEN e.MemberWifeID IS NOT NULL THEN 'Wife' ELSE 'Member' END
         , [Name] = CASE WHEN e.MemberChildId IS NOT NULL THEN c.ChildName WHEN e.MemberWifeID IS NOT NULL THEN w.WifeName ELSE m.MemberName END
         , [Qualification] = h.HighestQualification, [Specialization] = sp.AreaofSpecialization
         , [Institute] = e.Institute, [Degree Title] = e.DegreeTitle
         , [Degree Complete] = CASE WHEN CONVERT(varchar(5), e.DegreeComplete) IN ('1', 'True') THEN 'Yes' ELSE 'No' END
         , [Year] = e.DegreeCompleteInYear, [Total Marks] = e.TotalMarks, [Obtained Marks] = e.ObtainMarks, [Percentage] = e.Percentage
         , [Description] = e.Description
    FROM #M s
    JOIN dbo.tb_member_mst m ON m.memberId = s.memberId
    JOIN dbo.tb_member_edu_det e ON e.MemberID = m.memberId
    LEFT JOIN dbo.tb_member_education_HQ h ON h.HQID = e.HighestQualificationID
    LEFT JOIN dbo.tb_member_education_HQ_SP sp ON sp.HQSPId = e.AreaofSpecializationID
    LEFT JOIN dbo.tb_member_wife_det w ON w.memberwifeId = e.MemberWifeID
    LEFT JOIN dbo.tb_member_child_det c ON c.memberChildId = e.MemberChildId
    ORDER BY m.MemberShipNo, e.MemberEduID;

    -- 5 Professional
    SELECT [Membership No] = m.MemberShipNo, [Member] = m.MemberName
         , [Person] = CASE WHEN p.MemberChildID IS NOT NULL THEN 'Child' WHEN p.MemberWifeID IS NOT NULL THEN 'Wife' ELSE 'Member' END
         , [Name] = CASE WHEN p.MemberChildID IS NOT NULL THEN c.ChildName WHEN p.MemberWifeID IS NOT NULL THEN w.WifeName ELSE m.MemberName END
         , [Profession] = p.CurrentProfession, [Company] = p.CompanyName, [Position] = p.CurrentPosition
         , [Experience] = p.ProfessionalExperience, [Employment] = p.EmployeeUnEmployeed
    FROM #M s
    JOIN dbo.tb_member_mst m ON m.memberId = s.memberId
    JOIN dbo.tb_member_professional_det p ON p.MemberID = m.memberId
    LEFT JOIN dbo.tb_member_wife_det w ON w.memberwifeId = p.MemberWifeID
    LEFT JOIN dbo.tb_member_child_det c ON c.memberChildId = p.MemberChildID
    ORDER BY m.MemberShipNo, p.MemberProID;

    -- 6 Living history
    SELECT [Membership No] = m.MemberShipNo, [Member] = m.MemberName
         , [Date From] = CONVERT(varchar(11), l.DateFrom, 106), [Date To] = CONVERT(varchar(11), l.DateTo, 106)
         , [Address] = l.Address, [Remarks] = l.Remarks
    FROM #M s
    JOIN dbo.tb_member_mst m ON m.memberId = s.memberId
    JOIN dbo.tb_member_living_det l ON l.MemberId = m.memberId
    ORDER BY m.MemberShipNo, l.LivingId;

    -- 7 Documents (title and file path)
    SELECT [Membership No] = m.MemberShipNo, [Member] = m.MemberName
         , [Person] = CASE WHEN d.ChildID IS NOT NULL THEN 'Child' WHEN d.MemberWifeID IS NOT NULL THEN 'Wife' ELSE 'Member' END
         , [Document] = d.DocTitle, [File] = d.DocPath, [Type] = d.FileExtenstion, [Uploaded] = CONVERT(varchar(11), d.UploadDate, 106)
    FROM #M s
    JOIN dbo.tb_member_mst m ON m.memberId = s.memberId
    JOIN dbo.tb_member_doc d ON d.MemberID = m.memberId AND ISNULL(d.Del, 0) = 0
    ORDER BY m.MemberShipNo, d.DocId;

    -- 8 Donation history (every locked receipt of the member: monthly fee and other donations)
    SELECT [Membership No] = m.MemberShipNo, [Member] = m.MemberName
         , [Date] = CONVERT(varchar(11), f.TransDate, 106)
         , [Nature] = ISNULL(sm.SupportName, CASE f.SupportID WHEN 21 THEN 'Monthly Fee' ELSE CONVERT(varchar(20), f.SupportID) END)
         , [Amount] = CONVERT(numeric(18, 2), f.Credit)
         , [Payment Mode] = f.PaymentMode, [Cheque / Ref No] = f.ChequeNo
         , [Received In] = ac.AccountTitle
         , [Receipt No] = f.VoucherID
         , [Narration] = f.Narration
    FROM #M s
    JOIN dbo.tb_member_mst m ON m.memberId = s.memberId
    JOIN dbo.tb_member_monthly_fee f ON f.memberID = m.memberId AND f.TransType = 3 AND f.Locked = 1 AND f.Credit > 0
    LEFT JOIN dbo.tb_member_support_mst sm ON sm.SupportType = f.TransType AND sm.SupportId = f.SupportID
    LEFT JOIN dbo.Account_Master1 ac ON CONVERT(varchar(100), ac.AccountID) = CONVERT(varchar(100), f.AccountID) AND CONVERT(varchar(50), ac.CompanyID) = @CompanyID
    ORDER BY m.MemberShipNo, f.TransDate, f.memberFeeID;

    DROP TABLE #M;
END
GO

SET NOEXEC OFF;
GO


/* ################################################################
   PART: 22 Election voting and result   (source file: election_voting.sql)
   ################################################################ */
/* ==========================================================================
   Election: digital voting (Election Voting counter page) and Election Result
   Run once on the website database (KSVJClone). Safe to run again.

   The election tables and the old procedures already exist (tb_Election_*). What is added:
     sp_Election_VoterLookup   find the voter by membership no (full, or the number after the dash) or CNIC, with his vote status
     sp_Election_Ballot        the candidates the voter can choose from (positions that need voting, not withdrawn, opposed)
     sp_Election_CastBallot    ONE transaction: checks everything and saves the voter's entry + his votes (see the rules below)
     sp_Election_Result        turnout, votes per candidate (ranked within the position), list of voters
     tb_Election_Voter_Rule, sp_Election_VoterRule_sel / _upd   who may vote per election year (DOJ / Overseas switches; Member type always may)
   Menu entries: Election Voting, Election Result, Election Voter Setup (given to the roles that have the Election Year menu).

   Rules enforced by sp_Election_CastBallot (the old screen only checked them in the browser, and its duplicate check never
   worked because it compared an empty id):
     - the election year must exist for the company and be open (Active = 0)
     - the voter must be an active member (Status = 0, not deleted), of the Member type, or DOJ / Overseas only when Election Voter Setup allows it for the year (default: not allowed), and may vote only once per election year
     - manual = a paper ballot: only the voter's entry is saved (the paper is counted by hand), no candidates
     - computerized: at least one candidate; every candidate must belong to this election year, not withdrawn, opposed
       (Unopposed = 0) and in a position that needs voting; no more votes in a position than its seats (Sits)
   A unique index (election year, voter) also stops a second entry even if two counters save at the same moment.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---- one entry per voter and election year (only when the data has no duplicate) ---- */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Election_Votes_Cast_List_Voter' AND object_id = OBJECT_ID('dbo.tb_Election_Votes_Cast_List'))
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.tb_Election_Votes_Cast_List GROUP BY ElectionYearID, VoterMemberID HAVING COUNT(*) > 1)
        PRINT 'Index UX_Election_Votes_Cast_List_Voter NOT created: some voters have two entries in one election year (the procedure still refuses a second entry).';
    ELSE
        CREATE UNIQUE INDEX UX_Election_Votes_Cast_List_Voter ON dbo.tb_Election_Votes_Cast_List (ElectionYearID, VoterMemberID);
END
GO

/* ---- who may vote: per election year. A Member (type 0) may always vote; DOJ and Overseas only when allowed here (default: not allowed) ---- */
IF OBJECT_ID('dbo.tb_Election_Voter_Rule', 'U') IS NULL
    CREATE TABLE dbo.tb_Election_Voter_Rule
    (
        ElectionYearID  int          NOT NULL CONSTRAINT PK_tb_Election_Voter_Rule PRIMARY KEY,
        AllowDOJ        bit          NOT NULL CONSTRAINT DF_Election_Voter_Rule_DOJ DEFAULT (0),
        AllowOverseas   bit          NOT NULL CONSTRAINT DF_Election_Voter_Rule_Overseas DEFAULT (0),
        LastUpdateUser  varchar(50)  NULL,
        LastUpdateDate  datetime     NULL
    );
GO

IF OBJECT_ID('dbo.sp_Election_VoterRule_sel', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Election_VoterRule_sel AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Election_VoterRule_sel
(
    @CompanyID varchar(50)
)
AS
BEGIN
    SET NOCOUNT ON;

    -- every election year of the company (the open ones first) with the rule and the number of active members of each type
    SELECT y.ElectionYearID, y.ElectionYear, y.ElectionDate
         , IsOpen = CASE WHEN ISNULL(y.Active, 0) = 0 THEN 1 ELSE 0 END
         , AllowDOJ = CONVERT(int, ISNULL(r.AllowDOJ, 0)), AllowOverseas = CONVERT(int, ISNULL(r.AllowOverseas, 0))
         , Members  = (SELECT COUNT(*) FROM dbo.tb_member_mst m WHERE CONVERT(varchar(50), m.CompanyID) = @CompanyID AND ISNULL(m.Del, 0) = 0 AND CONVERT(varchar(5), m.Status) = '0' AND CONVERT(varchar(5), m.DughterOfJamat) = '0')
         , DOJ      = (SELECT COUNT(*) FROM dbo.tb_member_mst m WHERE CONVERT(varchar(50), m.CompanyID) = @CompanyID AND ISNULL(m.Del, 0) = 0 AND CONVERT(varchar(5), m.Status) = '0' AND CONVERT(varchar(5), m.DughterOfJamat) = '1')
         , Overseas = (SELECT COUNT(*) FROM dbo.tb_member_mst m WHERE CONVERT(varchar(50), m.CompanyID) = @CompanyID AND ISNULL(m.Del, 0) = 0 AND CONVERT(varchar(5), m.Status) = '0' AND CONVERT(varchar(5), m.DughterOfJamat) = '2')
         , Voters   = (SELECT COUNT(*) FROM dbo.tb_Election_Votes_Cast_List l WHERE l.ElectionYearID = y.ElectionYearID)
         , r.LastUpdateUser, r.LastUpdateDate
    FROM dbo.tb_Election_Years y
    LEFT JOIN dbo.tb_Election_Voter_Rule r ON r.ElectionYearID = y.ElectionYearID
    WHERE CONVERT(varchar(50), y.CompanyID) = @CompanyID
    ORDER BY CASE WHEN ISNULL(y.Active, 0) = 0 THEN 0 ELSE 1 END, y.ElectionYearID DESC;
END
GO

IF OBJECT_ID('dbo.sp_Election_VoterRule_upd', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Election_VoterRule_upd AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Election_VoterRule_upd
(
    @CompanyID      varchar(50),
    @ElectionYearID varchar(50),
    @AllowDOJ       varchar(5),
    @AllowOverseas  varchar(5),
    @User           varchar(50) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @y int = CONVERT(int, @ElectionYearID), @doj bit = CASE WHEN @AllowDOJ IN ('1', 'True') THEN 1 ELSE 0 END,
            @ov bit = CASE WHEN @AllowOverseas IN ('1', 'True') THEN 1 ELSE 0 END;

    IF NOT EXISTS (SELECT 1 FROM dbo.tb_Election_Years WHERE ElectionYearID = @y AND CONVERT(varchar(50), CompanyID) = @CompanyID)
        THROW 50011, 'This election year does not exist.', 1;

    IF EXISTS (SELECT 1 FROM dbo.tb_Election_Voter_Rule WHERE ElectionYearID = @y)
        UPDATE dbo.tb_Election_Voter_Rule SET AllowDOJ = @doj, AllowOverseas = @ov, LastUpdateUser = @User, LastUpdateDate = GETDATE() WHERE ElectionYearID = @y;
    ELSE
        INSERT dbo.tb_Election_Voter_Rule (ElectionYearID, AllowDOJ, AllowOverseas, LastUpdateUser, LastUpdateDate) VALUES (@y, @doj, @ov, @User, GETDATE());
END
GO

/* ---- 1 voter lookup ---- */
IF OBJECT_ID('dbo.sp_Election_VoterLookup', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Election_VoterLookup AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Election_VoterLookup
(
    @CompanyID     varchar(50),
    @ElectionYearID varchar(50),
    @MemberShipNo  varchar(100) = NULL,
    @CNICNo        varchar(100) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    SET @MemberShipNo = LTRIM(RTRIM(ISNULL(@MemberShipNo, '')));
    SET @CNICNo = LTRIM(RTRIM(ISNULL(@CNICNo, '')));

    IF @MemberShipNo = '' AND @CNICNo = ''
        RETURN;

    SELECT TOP 10
           m.memberId, m.MemberShipNo, m.MemberTitle, m.MemberName, m.MemberFatherName, m.CNICNo, m.CellNo, m.PicPath
         , Family = fam.FamilyName
         , MemberType = CASE CONVERT(varchar(5), m.DughterOfJamat) WHEN '0' THEN 'Member' WHEN '1' THEN 'DOJ' WHEN '2' THEN 'Overseas' ELSE '' END
         , IsActive = CASE WHEN CONVERT(varchar(5), m.Status) = '0' THEN 1 ELSE 0 END
         , CanVote = CASE WHEN CONVERT(varchar(5), m.Status) = '0' AND (CONVERT(varchar(5), m.DughterOfJamat) = '0' OR (CONVERT(varchar(5), m.DughterOfJamat) = '1' AND ISNULL(r.AllowDOJ, 0) = 1) OR (CONVERT(varchar(5), m.DughterOfJamat) = '2' AND ISNULL(r.AllowOverseas, 0) = 1)) THEN 1 ELSE 0 END     -- active, and Member type (or DOJ / Overseas when allowed for this election year)
         , Dues = CONVERT(numeric(18, 0), ISNULL(dbo.GetMemberFeeStatus(m.memberId, m.CompanyID, 21), 0))
         , VotesCasterListID = l.VotesCasterListID
         , CastingMethod = CASE CONVERT(varchar(5), l.CastingMethod) WHEN '1' THEN 'Computerized' WHEN '0' THEN 'Manual' ELSE '' END
         , VotedAt = l.TransDate
    FROM dbo.tb_member_mst m
    LEFT JOIN dbo.tb_member_family_mst fam ON fam.FamilyID = m.FamilyID
    LEFT JOIN dbo.tb_Election_Voter_Rule r ON CONVERT(varchar(50), r.ElectionYearID) = @ElectionYearID
    LEFT JOIN dbo.tb_Election_Votes_Cast_List l ON l.VoterMemberID = m.memberId
                                               AND CONVERT(varchar(50), l.ElectionYearID) = @ElectionYearID
    WHERE CONVERT(varchar(50), m.CompanyID) = @CompanyID AND ISNULL(m.Del, 0) = 0
      AND (   (@MemberShipNo <> '' AND (m.MemberShipNo = @MemberShipNo OR m.MemberShipNo LIKE '%-' + @MemberShipNo))
           OR (@CNICNo <> '' AND dbo.fn_CnicKey(m.CNICNo) = dbo.fn_CnicKey(@CNICNo)) )
    ORDER BY m.MemberShipNo;
END
GO

/* ---- 2 the ballot ---- */
IF OBJECT_ID('dbo.sp_Election_Ballot', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Election_Ballot AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Election_Ballot
(
    @CompanyID      varchar(50),
    @ElectionYearID varchar(50)
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT p.ElectionPositionID, p.PositionName, Sits = ISNULL(p.Sits, 1), OrderID = ISNULL(p.OrderID, 0)
         , c.ElectionContributorsID
         , m.MemberShipNo, m.MemberName, m.MemberFatherName, Family = fam.FamilyName, m.PicPath
    FROM dbo.tb_Election_Position p
    JOIN dbo.tb_Election_Years y ON y.ElectionYearID = p.ElectionYearID
    JOIN dbo.tb_Election_Contributors c ON c.ElectionPositionID = p.ElectionPositionID AND c.ElectionYearID = p.ElectionYearID
    JOIN dbo.tb_member_mst m ON m.memberId = c.MemberID
    LEFT JOIN dbo.tb_member_family_mst fam ON fam.FamilyID = m.FamilyID
    WHERE CONVERT(varchar(50), p.ElectionYearID) = @ElectionYearID AND CONVERT(varchar(50), y.CompanyID) = @CompanyID
      AND p.VotingRequired = 1
      AND c.Withdraw IS NULL
      AND ISNULL(CONVERT(varchar(5), c.Unopposed), '0') IN ('0', 'False')
    ORDER BY ISNULL(p.OrderID, 0), p.PositionName, m.MemberName;
END
GO

/* ---- 3 cast the ballot (one transaction) ---- */
IF OBJECT_ID('dbo.sp_Election_CastBallot', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Election_CastBallot AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Election_CastBallot
(
    @CompanyID       varchar(50),
    @ElectionYearID  varchar(50),
    @VoterMemberID   varchar(50),
    @CastingMethod   varchar(5),                 -- 0 manual (paper), 1 computerized
    @Candidates      varchar(max) = NULL         -- comma separated ElectionContributorsID (computerized only)
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @year int, @voter int, @method int, @listId int, @cnt int, @msg nvarchar(300);

    IF ISNUMERIC(@ElectionYearID) = 0 OR ISNUMERIC(@VoterMemberID) = 0 OR ISNUMERIC(@CompanyID) = 0
        THROW 50001, 'Election year, voter and company are required.', 1;

    SET @year = CONVERT(int, @ElectionYearID);
    SET @voter = CONVERT(int, @VoterMemberID);
    SET @method = CASE WHEN @CastingMethod = '1' THEN 1 ELSE 0 END;

    IF NOT EXISTS (SELECT 1 FROM dbo.tb_Election_Years WHERE ElectionYearID = @year AND CONVERT(varchar(50), CompanyID) = @CompanyID)
        THROW 50002, 'This election year does not exist.', 1;

    IF EXISTS (SELECT 1 FROM dbo.tb_Election_Years WHERE ElectionYearID = @year AND ISNULL(Active, 0) <> 0)
        THROW 50003, 'This election year is closed (not active): voting is not allowed.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.tb_member_mst WHERE memberId = @voter AND CONVERT(varchar(50), CompanyID) = @CompanyID
                   AND ISNULL(Del, 0) = 0 AND CONVERT(varchar(5), Status) = '0')
        THROW 50004, 'The voter is not an active member.', 1;

    -- Member type may always vote; DOJ / Overseas only when the Election Voter Setup allows them for this election year
    IF NOT EXISTS (SELECT 1 FROM dbo.tb_member_mst m
                   LEFT JOIN dbo.tb_Election_Voter_Rule r ON r.ElectionYearID = @year
                   WHERE m.memberId = @voter
                     AND (CONVERT(varchar(5), m.DughterOfJamat) = '0'
                          OR (CONVERT(varchar(5), m.DughterOfJamat) = '1' AND ISNULL(r.AllowDOJ, 0) = 1)
                          OR (CONVERT(varchar(5), m.DughterOfJamat) = '2' AND ISNULL(r.AllowOverseas, 0) = 1)))
        THROW 50010, 'This member type is not allowed to vote in this election year (see Election Voter Setup).', 1;

    -- the candidates: parsed into a table (a comma list, no function needed)
    CREATE TABLE #C (ElectionContributorsID int PRIMARY KEY);

    IF @method = 1
    BEGIN
        DECLARE @s varchar(max) = ISNULL(@Candidates, ''), @p int, @tok varchar(30);

        WHILE LEN(@s) > 0
        BEGIN
            SET @p = CHARINDEX(',', @s);
            SET @tok = LTRIM(RTRIM(CASE WHEN @p = 0 THEN @s ELSE LEFT(@s, @p - 1) END));
            SET @s = CASE WHEN @p = 0 THEN '' ELSE SUBSTRING(@s, @p + 1, LEN(@s)) END;

            IF @tok <> ''
            BEGIN
                IF ISNUMERIC(@tok) = 0
                    THROW 50005, 'The list of candidates is not valid.', 1;

                IF NOT EXISTS (SELECT 1 FROM #C WHERE ElectionContributorsID = CONVERT(int, @tok))
                    INSERT #C VALUES (CONVERT(int, @tok));
            END
        END

        SELECT @cnt = COUNT(*) FROM #C;

        IF @cnt = 0
            THROW 50006, 'Select at least one candidate.', 1;

        -- every candidate must be a valid choice of this election year
        IF EXISTS (SELECT 1 FROM #C x
                   WHERE NOT EXISTS (SELECT 1
                                     FROM dbo.tb_Election_Contributors c
                                     JOIN dbo.tb_Election_Position p ON p.ElectionPositionID = c.ElectionPositionID
                                     WHERE c.ElectionContributorsID = x.ElectionContributorsID AND c.ElectionYearID = @year
                                       AND p.ElectionYearID = @year AND p.VotingRequired = 1
                                       AND c.Withdraw IS NULL AND ISNULL(CONVERT(varchar(5), c.Unopposed), '0') IN ('0', 'False')))
            THROW 50007, 'A selected candidate is not on the ballot of this election year (withdrawn, unopposed or another year).', 1;

        -- no more votes in a position than its seats
        SELECT TOP 1 @msg = 'You can select at most ' + CONVERT(varchar(10), ISNULL(p.Sits, 1)) + ' member(s) for ' + p.PositionName + ', ' + CONVERT(varchar(10), COUNT(*)) + ' were selected.'
        FROM #C x
        JOIN dbo.tb_Election_Contributors c ON c.ElectionContributorsID = x.ElectionContributorsID
        JOIN dbo.tb_Election_Position p ON p.ElectionPositionID = c.ElectionPositionID
        GROUP BY p.ElectionPositionID, p.PositionName, p.Sits
        HAVING COUNT(*) > ISNULL(p.Sits, 1);

        IF @msg IS NOT NULL
            THROW 50008, @msg, 1;
    END

    BEGIN TRAN;

    IF EXISTS (SELECT 1 FROM dbo.tb_Election_Votes_Cast_List WITH (UPDLOCK, HOLDLOCK)
               WHERE ElectionYearID = @year AND VoterMemberID = @voter)
    BEGIN
        ROLLBACK TRAN;
        THROW 50009, 'This member has already voted in this election year.', 1;
    END

    INSERT INTO dbo.tb_Election_Votes_Cast_List (CompanyID, ElectionYearID, VoterMemberID, CastingMethod, TransDate)
    VALUES (CONVERT(int, @CompanyID), @year, @voter, @method, GETDATE());

    SET @listId = SCOPE_IDENTITY();

    IF @method = 1
        INSERT INTO dbo.tb_Election_Votes_Cast (VotesCasterListID, CompanyID, ElectionYearID, VoterMemberID, CastingMethod, ElectionContributorsID, ElectionPositionID, Votes)
        SELECT @listId, CONVERT(int, @CompanyID), @year, @voter, 1, c.ElectionContributorsID, c.ElectionPositionID, 1
        FROM #C x JOIN dbo.tb_Election_Contributors c ON c.ElectionContributorsID = x.ElectionContributorsID;

    COMMIT TRAN;

    SELECT VotesCasterListID = @listId;
END
GO

/* ---- 4 result ---- */
IF OBJECT_ID('dbo.sp_Election_Result', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Election_Result AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Election_Result
(
    @CompanyID      varchar(50),
    @ElectionYearID varchar(50)
)
AS
BEGIN
    SET NOCOUNT ON;

    -- 1 turnout
    SELECT Voters      = COUNT(*)
         , Computerized = SUM(CASE WHEN CONVERT(varchar(5), l.CastingMethod) = '1' THEN 1 ELSE 0 END)
         , Manual       = SUM(CASE WHEN CONVERT(varchar(5), l.CastingMethod) = '0' THEN 1 ELSE 0 END)
         , ActiveMembers = (SELECT COUNT(*) FROM dbo.tb_member_mst m LEFT JOIN dbo.tb_Election_Voter_Rule r ON CONVERT(varchar(50), r.ElectionYearID) = @ElectionYearID
                            WHERE CONVERT(varchar(50), m.CompanyID) = @CompanyID AND ISNULL(m.Del, 0) = 0 AND CONVERT(varchar(5), m.Status) = '0'     -- members who may vote in this year
                              AND (CONVERT(varchar(5), m.DughterOfJamat) = '0' OR (CONVERT(varchar(5), m.DughterOfJamat) = '1' AND ISNULL(r.AllowDOJ, 0) = 1) OR (CONVERT(varchar(5), m.DughterOfJamat) = '2' AND ISNULL(r.AllowOverseas, 0) = 1)))
    FROM dbo.tb_Election_Votes_Cast_List l
    WHERE CONVERT(varchar(50), l.ElectionYearID) = @ElectionYearID;     -- (old rows carry another CompanyID: the election year is the filter)

    -- 2 the candidates of every position with their votes (computerized votes), ranked inside the position
    SELECT p.ElectionPositionID, p.PositionName, Sits = ISNULL(p.Sits, 1), OrderID = ISNULL(p.OrderID, 0)
         , VotingRequired = CASE WHEN p.VotingRequired = 1 THEN 'Opposed' ELSE 'Unopposed' END
         , c.ElectionContributorsID, m.MemberShipNo, m.MemberName, m.MemberFatherName, Family = fam.FamilyName, m.PicPath
         , Unopposed = CASE WHEN ISNULL(CONVERT(varchar(5), c.Unopposed), '0') IN ('1', 'True') THEN 'Yes' ELSE 'No' END
         , Withdrawn = CASE WHEN c.Withdraw IS NULL THEN 'No' ELSE 'Yes' END
         , Elected = CASE WHEN ISNULL(CONVERT(varchar(5), c.Elected), '0') IN ('1', 'True') THEN 'Yes' ELSE 'No' END
         , Votes = (SELECT COUNT(*) FROM dbo.tb_Election_Votes_Cast v WHERE v.ElectionContributorsID = c.ElectionContributorsID AND v.ElectionYearID = c.ElectionYearID)
    FROM dbo.tb_Election_Position p
    JOIN dbo.tb_Election_Years y ON y.ElectionYearID = p.ElectionYearID
    JOIN dbo.tb_Election_Contributors c ON c.ElectionPositionID = p.ElectionPositionID AND c.ElectionYearID = p.ElectionYearID
    JOIN dbo.tb_member_mst m ON m.memberId = c.MemberID
    LEFT JOIN dbo.tb_member_family_mst fam ON fam.FamilyID = m.FamilyID
    WHERE CONVERT(varchar(50), p.ElectionYearID) = @ElectionYearID AND CONVERT(varchar(50), y.CompanyID) = @CompanyID
    ORDER BY ISNULL(p.OrderID, 0), p.PositionName,
             (SELECT COUNT(*) FROM dbo.tb_Election_Votes_Cast v WHERE v.ElectionContributorsID = c.ElectionContributorsID AND v.ElectionYearID = c.ElectionYearID) DESC, m.MemberName;

    -- 3 who voted (not for whom)
    SELECT l.VotesCasterListID, m.MemberShipNo, m.MemberName, m.MemberFatherName, Family = fam.FamilyName
         , Method = CASE CONVERT(varchar(5), l.CastingMethod) WHEN '1' THEN 'Computerized' WHEN '0' THEN 'Manual' ELSE '' END
         , VotedAt = l.TransDate
    FROM dbo.tb_Election_Votes_Cast_List l
    JOIN dbo.tb_member_mst m ON m.memberId = l.VoterMemberID
    LEFT JOIN dbo.tb_member_family_mst fam ON fam.FamilyID = m.FamilyID
    WHERE CONVERT(varchar(50), l.ElectionYearID) = @ElectionYearID
    ORDER BY l.TransDate, l.VotesCasterListID;
END
GO

/* ---- menu entries (same roles as the Election Year menu) ---- */
IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'ElectionYear.aspx')
    RAISERROR('ElectionYear.aspx not found in User_RoleAccessMaster - menu entries NOT added.', 16, 1)
ELSE
BEGIN
    DECLARE @pages TABLE (Title varchar(100), Page varchar(100), Ord int);
    INSERT @pages VALUES ('Election Voting', 'ElectionVoting.aspx', 1), ('Election Result', 'ElectionResult.aspx', 2), ('Election Voter Setup', 'ElectionVoterSetup.aspx', 3);

    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT p.Title, p.Page, '', '', '', s.GroupName, ISNULL(s.Sort, 0) + p.Ord, s.CompanyID
    FROM dbo.User_RoleAccessMaster s CROSS JOIN @pages p
    WHERE s.ForMenu = 'ElectionYear.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = p.Page AND x.CompanyID = s.CompanyID);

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
    JOIN dbo.User_RoleAccessMaster s ON s.ForMenu = ''ElectionYear.aspx'' AND s.CompanyID = n.CompanyID
    JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = s.RoleAccessMasterId
    WHERE n.ForMenu IN (''ElectionVoting.aspx'', ''ElectionResult.aspx'', ''ElectionVoterSetup.aspx'')
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql;
END
GO

-- check
SELECT m.ForMenu, m.MenuName, m.GroupName, m.CompanyID, COUNT(d.RoleId) AS Roles
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu IN ('ElectionYear.aspx', 'ElectionVoting.aspx', 'ElectionResult.aspx', 'ElectionVoterSetup.aspx')
GROUP BY m.ForMenu, m.MenuName, m.GroupName, m.CompanyID;
GO

SET NOEXEC OFF;
GO


/* ################################################################
   PART: 23 Donation Pivot   (source file: donation_pivot.sql)
   ################################################################ */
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


/* ################################################################
   PART: 24 Voucher posting balance check   (source file: voucher_post_balance.sql)
   ################################################################ */
/* ==========================================================================
   Vouchers: a voucher is never posted when debit and credit are not equal
   Run once on the website database (KSVJClone). Safe to run again.
   Already refused before: Account_Voucher_Save and Account_Voucher_Post refuse a Journal voucher whose total debit and total credit differ.
   Added: a last check inside Account_Voucher_Post for EVERY voucher type (PV, RV, JV): the ledger lines just written
   (Account_Transaction of the voucher) must balance, otherwise the posting is rolled back and the error is shown.
   (The rest of the procedure is unchanged: it is the current one with that check added before the voucher is marked posted.)
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.Account_Voucher_Post', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.Account_Voucher_Post AS RETURN 0');
GO
ALTER PROCEDURE dbo.Account_Voucher_Post
(
     @CompanyID varchar(100) = NULL
    ,@VoucherId bigint       = NULL
    ,@UserId    varchar(50)  = NULL
    ,@Inner     bit          = 0          -- 1 = called by Account_Voucher_Save (no result row, raises the error)
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Company int = TRY_CONVERT(int, @CompanyID), @Type varchar(10), @Post bit, @Fy int, @BankId varchar(50), @Msg varchar(300);

    SELECT @Type = VoucherType, @Post = ISNULL(IsPost, 0), @Fy = FiscalYearId, @BankId = AccountIDNew
    FROM dbo.Account_VoucherEMaster WHERE CompanyId = @Company AND VoucherId = @VoucherId;

    SET @Msg = CASE
        WHEN @Type IS NULL THEN 'The voucher was not found.'
        WHEN @Post = 1 THEN 'The voucher is already posted.'
        WHEN dbo.fnFiscalYearIsOpen(CONVERT(varchar(50), @Company), @Fy) = 0 THEN 'This fiscal year is closed: the voucher cannot be posted.'
        WHEN NOT EXISTS (SELECT 1 FROM dbo.Account_VoucherEDetail WHERE CompanyId = @Company AND VoucherId = @VoucherId) THEN 'The voucher has no lines.'
        WHEN @Type = 'JV' AND (SELECT ROUND(SUM(ISNULL(Debit, 0)) - SUM(ISNULL(Credit, 0)), 2) FROM dbo.Account_VoucherEDetail WHERE VoucherId = @VoucherId) <> 0
            THEN 'Total debit and total credit must be equal.'
        WHEN @Type IN ('PV', 'RV') AND @BankId IS NULL THEN 'The cash / bank account is missing.'
        END;

    IF @Msg IS NOT NULL
    BEGIN
        IF @Inner = 1 THROW 50001, @Msg, 1;
        SELECT 'ERR' AS Result, @Msg AS Message, @VoucherId AS VoucherId; RETURN;
    END

    BEGIN TRY
        BEGIN TRAN;

        INSERT INTO dbo.Account_Transaction
            (CompanyId, VoucherId, VoucherDetailId, TransDate, TransactionDate, FiscalYearId, TransTag, AccountIDNew,
             Narration, ExchangeRate, CurrencyID, CountryId, Debit, Credit, ChequeNo, ChequeDate, PDC, LastUpdateUser, LastUpdateDate)
        SELECT m.CompanyId, m.VoucherId, d.VoucherDetailId, m.TransDate, m.VoucherDate, m.FiscalYearId, m.VoucherType,
               x.AccountId, d.Narration, 1, 1, m.CountryId, x.Debit, x.Credit, d.ChequeNo, d.ChequeDate, 0, @UserId, GETDATE()
        FROM dbo.Account_VoucherEMaster m
        JOIN dbo.Account_VoucherEDetail d ON d.VoucherId = m.VoucherId
        CROSS APPLY (
              SELECT AccountId = d.AccountIDNew, Debit = ISNULL(d.Debit, 0), Credit = ISNULL(d.Credit, 0)
              UNION ALL
              SELECT m.AccountIDNew, ISNULL(d.Credit, 0), ISNULL(d.Debit, 0) WHERE m.VoucherType IN ('PV', 'RV')
        ) x
        WHERE m.VoucherId = @VoucherId AND m.CompanyId = @Company;

        -- safety net for EVERY voucher type: what was just written to the ledger must balance (debit = credit); otherwise nothing is posted
        IF (SELECT ROUND(SUM(ISNULL(Debit, 0)) - SUM(ISNULL(Credit, 0)), 2) FROM dbo.Account_Transaction WHERE CompanyId = @Company AND VoucherId = @VoucherId) <> 0
            THROW 50002, 'Total debit and total credit must be equal: the voucher was not posted.', 1;

        UPDATE dbo.Account_VoucherEMaster
        SET IsPost = 1, LastUpdateOn = GETDATE(), LastUpdateBy = TRY_CONVERT(int, @UserId)
        WHERE VoucherId = @VoucherId AND CompanyId = @Company;

        COMMIT;
        IF @Inner = 0 SELECT 'OK' AS Result, 'Voucher posted.' AS Message, @VoucherId AS VoucherId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        SET @Msg = ERROR_MESSAGE();
        IF @Inner = 1 THROW 50001, @Msg, 1;
        SELECT 'ERR', @Msg, @VoucherId;
    END CATCH
END


GO

-- check: unposted vouchers whose lines do not balance (Journal) - they cannot be posted until they are corrected
SELECT m.VoucherId, m.VoucherType, m.VoucherDate, Debit = SUM(ISNULL(d.Debit, 0)), Credit = SUM(ISNULL(d.Credit, 0))
FROM dbo.Account_VoucherEMaster m JOIN dbo.Account_VoucherEDetail d ON d.VoucherId = m.VoucherId
WHERE m.VoucherType = 'JV' AND ISNULL(m.IsPost, 0) = 0
GROUP BY m.VoucherId, m.VoucherType, m.VoucherDate
HAVING ROUND(SUM(ISNULL(d.Debit, 0)) - SUM(ISNULL(d.Credit, 0)), 2) <> 0;
GO

SET NOEXEC OFF;
GO


/* ################################################################
   PART: 25 Loan Register + Loan Reports   (source file: loan_register.sql)
   ################################################################ */
/* ==========================================================================
   Loan Register + Loan Reports (loan issuance, recovery, reports of Loan.xlsx)
   Run once on the website database (KSVJClone). Safe to run again.

   1  tb_member_loan_det: new columns (all NULL-able, old pages keep working)
        LoanCategory        Staff | H.E. | Member | Wasahat   (the "Category" column of Loan.xlsx)
        EmployeeID          staff borrower (Employee_mst)
        BorrowerName / BorrowerFatherName / BorrowerContact   borrower shown on the reports (a staff or other borrower
                            who is not a member, or the student name of an H.E. loan)
        Guarantor1Name / Guarantor1Contact / Guarantor1Amount, Guarantor2Name / Guarantor2Contact / Guarantor2Amount
        BondPaper, AdvanceCheques  (Yes / No)
        PreviousLoanAmount  an older loan of the same borrower, settled before July 2021 (column "Previous" of Loan.xlsx)
        LoanSerialNo        serial no of the loan (the "Serial No." of the Loan.xlsx sheets; new loans get the next one)
        Remarks
   2  sp_tb_member_loan_det_sel: LEFT JOIN on member / family / nature, so a staff loan (no member) is not lost;
      MemberName falls back to the borrower name.
   3  sp_tb_member_loan_payment_sel_RunningBalance: running balance per loan (was per member: wrong for a member
      with two loans, NULL for a staff loan).
   4  sp_Loan_Register_List     every loan with borrower, guarantors, paid / received / balance, last receipt, status
      sp_Loan_Register_Save     add / edit a loan (Loan Register page)
      sp_Loan_Register_Delete   delete a loan without payments
      sp_Loan_Register_Lookups  members, staff (Employee_mst), children of a member
      sp_Loan_Report_Monthly    paid / received per loan and month for a period (+ balance before the period)
   5  menu: Member -> Loan Register (roles of Members), Reports -> Loan Reports (roles of Members Ledger)

   Ledger convention of tb_member_loan_payment (unchanged): Credit = paid to the borrower (loan issued),
   Debit = received from the borrower (recovery).
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---- 1 columns ---- */
IF COL_LENGTH('dbo.tb_member_loan_det', 'LoanCategory') IS NULL       ALTER TABLE dbo.tb_member_loan_det ADD LoanCategory varchar(20) NULL;
IF COL_LENGTH('dbo.tb_member_loan_det', 'EmployeeID') IS NULL         ALTER TABLE dbo.tb_member_loan_det ADD EmployeeID int NULL;
IF COL_LENGTH('dbo.tb_member_loan_det', 'BorrowerName') IS NULL       ALTER TABLE dbo.tb_member_loan_det ADD BorrowerName varchar(200) NULL;
IF COL_LENGTH('dbo.tb_member_loan_det', 'BorrowerFatherName') IS NULL ALTER TABLE dbo.tb_member_loan_det ADD BorrowerFatherName varchar(200) NULL;
IF COL_LENGTH('dbo.tb_member_loan_det', 'BorrowerContact') IS NULL    ALTER TABLE dbo.tb_member_loan_det ADD BorrowerContact varchar(200) NULL;
IF COL_LENGTH('dbo.tb_member_loan_det', 'Guarantor1Name') IS NULL     ALTER TABLE dbo.tb_member_loan_det ADD Guarantor1Name varchar(200) NULL;
IF COL_LENGTH('dbo.tb_member_loan_det', 'Guarantor1Contact') IS NULL  ALTER TABLE dbo.tb_member_loan_det ADD Guarantor1Contact varchar(200) NULL;
IF COL_LENGTH('dbo.tb_member_loan_det', 'Guarantor1Amount') IS NULL   ALTER TABLE dbo.tb_member_loan_det ADD Guarantor1Amount numeric(18,2) NULL;
IF COL_LENGTH('dbo.tb_member_loan_det', 'Guarantor2Name') IS NULL     ALTER TABLE dbo.tb_member_loan_det ADD Guarantor2Name varchar(200) NULL;
IF COL_LENGTH('dbo.tb_member_loan_det', 'Guarantor2Contact') IS NULL  ALTER TABLE dbo.tb_member_loan_det ADD Guarantor2Contact varchar(200) NULL;
IF COL_LENGTH('dbo.tb_member_loan_det', 'Guarantor2Amount') IS NULL   ALTER TABLE dbo.tb_member_loan_det ADD Guarantor2Amount numeric(18,2) NULL;
IF COL_LENGTH('dbo.tb_member_loan_det', 'BondPaper') IS NULL          ALTER TABLE dbo.tb_member_loan_det ADD BondPaper varchar(10) NULL;
IF COL_LENGTH('dbo.tb_member_loan_det', 'AdvanceCheques') IS NULL     ALTER TABLE dbo.tb_member_loan_det ADD AdvanceCheques varchar(10) NULL;
IF COL_LENGTH('dbo.tb_member_loan_det', 'PreviousLoanAmount') IS NULL ALTER TABLE dbo.tb_member_loan_det ADD PreviousLoanAmount numeric(18,2) NULL;
IF COL_LENGTH('dbo.tb_member_loan_det', 'LoanSerialNo') IS NULL       ALTER TABLE dbo.tb_member_loan_det ADD LoanSerialNo int NULL;
IF COL_LENGTH('dbo.tb_member_loan_det', 'Remarks') IS NULL            ALTER TABLE dbo.tb_member_loan_det ADD Remarks varchar(500) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_tb_member_loan_payment_LoanApprovalID' AND object_id = OBJECT_ID('dbo.tb_member_loan_payment'))
    CREATE INDEX IX_tb_member_loan_payment_LoanApprovalID ON dbo.tb_member_loan_payment (LoanApprovalID, TransDate) INCLUDE (Credit, Debit);
GO

/* ---- 2 sp_tb_member_loan_det_sel (member pages): a loan without a member is kept ---- */
ALTER PROCEDURE [dbo].[sp_tb_member_loan_det_sel]
(
     @LoanApprovalID            varchar(500) = NULL
    ,@CompanyID                 varchar(500) = NULL
    ,@TransDate                 varchar(500) = NULL
    ,@MemberID                  varchar(500) = NULL
    ,@RequestDate               varchar(500) = NULL
    ,@ApprovedOn                varchar(500) = NULL
    ,@LoanApprovedBy            varchar(500) = NULL
    ,@LoanFor                   varchar(500) = NULL
    ,@memberChildID             varchar(500) = NULL
    ,@EducationTitle            varchar(500) = NULL
    ,@EducationCenterName       varchar(500) = NULL
    ,@EducationDuration         varchar(500) = NULL
    ,@FirstRecomendation        varchar(500) = NULL
    ,@SecondRecomendation       varchar(500) = NULL
    ,@RequestAmount             varchar(500) = NULL
    ,@ApprovedAmount            varchar(500) = NULL
    ,@NoOfSemesters             varchar(500) = NULL
    ,@PerSemesters              varchar(500) = NULL
    ,@CurrentStatus             varchar(500) = NULL
    ,@RecoveryStartingMonth     varchar(500) = NULL
    ,@NoOfInstalment            varchar(500) = NULL
    ,@InstalmentAmt             varchar(500) = NULL
    ,@InstalmentPlan            varchar(500) = NULL
    ,@DocID                     varchar(500) = NULL
    ,@EuducationSupportID       varchar(500) = NULL
    ,@Locked                    varchar(500) = NULL
    ,@Gender                    varchar(100) = NULL
    ,@FamilyID                  varchar(100) = NULL
    ,@DaughterOfJamat           varchar(100) = NULL
)
AS
BEGIN
    -- LEFT JOIN on member / nature / family (Loan Register): a staff loan or a loan of a borrower who is not a member
    -- has no member row; MemberName then shows the borrower name.
    SELECT a.*, b.MemberShipNo, FirstRecomendation1 = c.MemberName
            , SecondRecomendation1 = d.MemberName, e.ChildName
            , Approvedby = f.MemberName
            , MemberName = COALESCE(b.MemberName, a.BorrowerName, '')
            , FamilyName = h.FamilyName
            , MemberFatherName = COALESCE(b.MemberFatherName, a.BorrowerFatherName, '')
            , Loanfor1 = g.SupportName
            , SupportName = 'Loan For: ' + ISNULL(g.SupportName, '')
            , MemberShipDate = b.MemberShipDt
            , InstalmentPlan = CASE WHEN a.InstalmentPlan = 0 THEN 'Monthly' ELSE
                               CASE WHEN a.InstalmentPlan = 1 THEN 'Every 3 Years' ELSE
                               CASE WHEN a.InstalmentPlan = 2 THEN 'Half Yearly' ELSE
                               CASE WHEN a.InstalmentPlan = 3 THEN 'Yearly' ELSE '' END END END END
            , NoOfInstalments = CONVERT(numeric(18,0), CASE WHEN ISNULL(a.InstalmentAmt, 0) = 0 THEN 0 ELSE
                               CASE WHEN a.InstalmentPlan IN (0, 1, 2, 3) THEN ApprovedAmount/InstalmentAmt ELSE 0 END END)
            , a.InstalmentAmt
            , StartDate = a.RecoveryStartingMonth
            , AmtPaid = (SELECT ISNULL(SUM(Credit),0) FROM tb_member_loan_payment WHERE LoanApprovalID = a.LoanApprovalID)
            , AmtReceived = (SELECT ISNULL(SUM(Debit),0) FROM tb_member_loan_payment WHERE LoanApprovalID = a.LoanApprovalID)
            , AmtBalance = (SELECT ISNULL(SUM(Credit),0) - ISNULL(SUM(Debit),0) FROM tb_member_loan_payment WHERE LoanApprovalID = a.LoanApprovalID)
    FROM tb_member_loan_det a
    LEFT JOIN tb_member_mst b ON a.MemberID = b.memberId
    LEFT JOIN tb_member_mst c ON a.FirstRecomendation = c.memberId
    LEFT JOIN tb_member_mst d ON a.SecondRecomendation = d.memberId
    LEFT JOIN tb_member_child_det e ON a.memberChildID = e.memberChildId
    LEFT JOIN tb_member_mst f ON a.LoanApprovedBy = f.memberID
    LEFT JOIN tb_member_support_mst g ON g.SupportId = a.LoanFor
    LEFT JOIN tb_member_family_mst h ON h.FamilyID = b.FamilyID
    WHERE (a.LoanApprovalID = @LoanApprovalID OR @LoanApprovalID = '' OR @LoanApprovalID = '0' OR @LoanApprovalID IS NULL)
      AND (a.memberid = @memberid OR @memberid = '' OR @memberid = '0' OR @memberid IS NULL)
      AND (a.memberChildID = @memberChildID OR @memberChildID = '' OR @memberChildID = '0' OR @memberChildID IS NULL)
      AND (a.CompanyID = @CompanyID OR @CompanyID = '' OR @CompanyID = '0' OR @CompanyID IS NULL)
      AND (a.LoanFor = @LoanFor OR @LoanFor = '' OR @LoanFor = '0' OR @LoanFor IS NULL)
      AND (b.Gender = @Gender OR @Gender = '' OR @Gender = '0' OR @Gender IS NULL)
      AND (b.FamilyID = @FamilyID OR @FamilyID = '' OR @FamilyID = '0' OR @FamilyID IS NULL)
      AND (b.DughterOfJamat = @DaughterOfJamat OR @DaughterOfJamat = '' OR @DaughterOfJamat = '0' OR @DaughterOfJamat IS NULL)
END
GO

/* ---- 3 running balance per loan ---- */
ALTER PROCEDURE [dbo].[sp_tb_member_loan_payment_sel_RunningBalance]
(
     @LoanPaymentID     varchar(500) = NULL
    ,@LoanApprovalID    varchar(500) = NULL
    ,@CompanyID         varchar(100) = NULL
    ,@LoanFor           varchar(100) = NULL
    ,@MemberID          varchar(100) = NULL
    ,@TransDate         varchar(500) = NULL
    ,@Post              varchar(500) = NULL
    ,@VoucherId         varchar(500) = NULL
    ,@Debit             varchar(500) = NULL
    ,@Credit            varchar(500) = NULL
    ,@ChequeOrCash      varchar(500) = NULL
    ,@ChequeNo          varchar(500) = NULL
    ,@ChequeDate        varchar(500) = NULL
)
AS
BEGIN
    -- the running balance is per loan (it was per member: a member with two loans got one mixed balance,
    -- a loan without a member got NULL)
    DECLARE @MyTable2 TABLE (
        RowID int IDENTITY(1,1),
        LoanPaymentID int,
        MemberID varchar(100),
        LoanApprovalId int,
        TransDate datetime,
        Post varchar(1),
        Credit decimal(18,2),
        Debit decimal(18,2),
        ChequeOrCash varchar(100),
        ChequeNo varchar(100),
        ChequeDate datetime,
        VoucherId varchar(100),
        Remarks varchar(800)
        PRIMARY KEY CLUSTERED (RowID, TransDate)
    )

    INSERT INTO @MyTable2 (LoanPaymentID, MemberID, LoanApprovalId, TransDate, Post, Credit, Debit, ChequeOrCash, ChequeNo, ChequeDate, VoucherId, Remarks)
    SELECT aa.LoanPaymentID, aa.MemberID, LoanApprovalID, TransDate
         , Post, ISNULL(Credit, 0), ISNULL(Debit, 0), ChequeOrCash, ChequeNo, ChequeDate = ISNULL(ChequeDate,TransDate), VoucherId, Remarks
    FROM tb_member_loan_payment aa
    WHERE (aa.LoanApprovalID = @LoanApprovalID OR @LoanApprovalID = '' OR @LoanApprovalID = '0' OR @LoanApprovalID IS NULL)
    ORDER BY TransDate, LoanPaymentID

    SELECT *
         , RunningTotal = (SELECT SUM(B.Credit - B.Debit)
                            FROM @MyTable2 B
                            WHERE b.RowId <= a.RowId AND B.RowID > 0
                              AND a.LoanApprovalId = b.LoanApprovalId)
    FROM @MyTable2 a
    WHERE A.RowID > 0
    ORDER BY TransDate, LoanPaymentID
END
GO

/* ---- 4 Loan Register procedures ---- */
IF OBJECT_ID('dbo.sp_Loan_Register_List', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Loan_Register_List AS RETURN 0');
GO
-- Every loan (or one: @LoanApprovalID) with the borrower, guarantors and paid / received / balance up to @AsAt (empty = all).
-- Borrower: the borrower name of the loan, else the child (H.E. loan of a member's child), else the staff, else the member.
-- Status: Cleared (paid and nothing left, or only an older loan settled before July 2021), Running (balance left),
-- Not paid (nothing paid yet).
-- @Category: Staff | H.E. | Member | Wasahat ('' = all). @Status: Running | Cleared | Not paid ('' = all).
ALTER PROCEDURE dbo.sp_Loan_Register_List
(
    @CompanyID      varchar(50)  = NULL,
    @LoanApprovalID varchar(50)  = NULL,
    @Category       varchar(20)  = NULL,
    @Status         varchar(20)  = NULL,
    @AsAt           varchar(20)  = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    SET @LoanApprovalID = LTRIM(RTRIM(ISNULL(@LoanApprovalID, '')));
    SET @Category = LTRIM(RTRIM(ISNULL(@Category, '')));
    SET @Status = LTRIM(RTRIM(ISNULL(@Status, '')));

    DECLARE @to datetime = NULL;
    IF LTRIM(RTRIM(ISNULL(@AsAt, ''))) <> '' SET @to = DATEADD(DAY, 1, CONVERT(datetime, @AsAt, 120));

    SELECT *
    FROM (
        SELECT a.LoanApprovalID, a.LoanSerialNo, a.CompanyID,
               BorrowerType = CASE WHEN ISNULL(a.MemberID, 0) <> 0 THEN 'Member'
                                   WHEN ISNULL(a.EmployeeID, 0) <> 0 OR a.LoanCategory = 'Staff' THEN 'Staff' ELSE 'Other' END,
               Borrower = COALESCE(NULLIF(LTRIM(RTRIM(a.BorrowerName)), ''), e.ChildName, emp.EmpName, b.MemberName, ''),
               FatherName = COALESCE(NULLIF(LTRIM(RTRIM(a.BorrowerFatherName)), ''),
                                     CASE WHEN e.memberChildId IS NOT NULL THEN b.MemberName END, emp.FatherName, b.MemberFatherName, ''),
               Contact = COALESCE(NULLIF(LTRIM(RTRIM(a.BorrowerContact)), ''), emp.CellNo, b.CellNo, ''),
               a.MemberID, b.MemberShipNo, MemberName = b.MemberName, a.memberChildID, e.ChildName,
               a.EmployeeID, emp.EmpName, emp.EmpCode,
               LoanCategory = ISNULL(NULLIF(a.LoanCategory, ''), CASE WHEN a.LoanFor IN ('16', '37', '42') THEN 'H.E.' ELSE 'Member' END),
               a.LoanFor, LoanForName = ISNULL(g.SupportName, ''),
               a.RequestDate, a.ApprovedOn, a.TransDate, a.RequestAmount, a.ApprovedAmount,
               a.RecoveryStartingMonth, a.InstalmentPlan, a.InstalmentAmt, a.CurrentStatus,
               a.Guarantor1Name, a.Guarantor1Contact, a.Guarantor1Amount,
               a.Guarantor2Name, a.Guarantor2Contact, a.Guarantor2Amount,
               a.BondPaper, a.AdvanceCheques, a.PreviousLoanAmount, a.Remarks, a.Locked,
               Paid = ISNULL(p.Paid, 0), Received = ISNULL(p.Received, 0), Balance = ISNULL(p.Paid, 0) - ISNULL(p.Received, 0),
               FirstPaid = p.FirstPaid, LastPaid = p.LastPaid, LastReceived = p.LastReceived, Entries = ISNULL(p.Entries, 0),
               LoanStatus = CASE WHEN ISNULL(p.Paid, 0) = 0 THEN CASE WHEN ISNULL(a.PreviousLoanAmount, 0) > 0 THEN 'Cleared' ELSE 'Not paid' END
                                 WHEN ISNULL(p.Paid, 0) - ISNULL(p.Received, 0) > 0 THEN 'Running' ELSE 'Cleared' END
        FROM tb_member_loan_det a
        LEFT JOIN tb_member_mst b ON b.memberId = a.MemberID AND ISNULL(a.MemberID, 0) <> 0
        LEFT JOIN tb_member_child_det e ON e.memberChildId = a.memberChildID AND ISNULL(a.memberChildID, 0) <> 0
        LEFT JOIN Employee_mst emp ON emp.EmpId = a.EmployeeID AND ISNULL(a.EmployeeID, 0) <> 0
        LEFT JOIN tb_member_support_mst g ON g.SupportID = a.LoanFor
        LEFT JOIN (SELECT LoanApprovalID,
                          Paid = SUM(ISNULL(Credit, 0)), Received = SUM(ISNULL(Debit, 0)),
                          FirstPaid = MIN(CASE WHEN ISNULL(Credit, 0) <> 0 THEN TransDate END),
                          LastPaid = MAX(CASE WHEN ISNULL(Credit, 0) <> 0 THEN TransDate END),
                          LastReceived = MAX(CASE WHEN ISNULL(Debit, 0) <> 0 THEN TransDate END),
                          Entries = COUNT(*)
                   FROM tb_member_loan_payment
                   WHERE @to IS NULL OR TransDate < @to
                   GROUP BY LoanApprovalID) p ON p.LoanApprovalID = a.LoanApprovalID
        WHERE (a.CompanyID = @CompanyID OR ISNULL(@CompanyID, '') IN ('', '0'))
          AND (@LoanApprovalID IN ('', '0') OR CONVERT(varchar(20), a.LoanApprovalID) = @LoanApprovalID)
    ) x
    WHERE (@Category = '' OR x.LoanCategory = @Category)
      AND (@Status = '' OR x.LoanStatus = @Status)
    ORDER BY CASE x.LoanCategory WHEN 'Staff' THEN 1 WHEN 'H.E.' THEN 2 WHEN 'Member' THEN 3 WHEN 'Wasahat' THEN 4 ELSE 5 END,
             ISNULL(x.LoanSerialNo, 2147483647), x.LoanApprovalID;
END
GO

IF OBJECT_ID('dbo.sp_Loan_Register_Save', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Loan_Register_Save AS RETURN 0');
GO
-- Add (@LoanApprovalID empty) or edit a loan. Returns the LoanApprovalID.
-- A borrower is required: a member (optionally a child of that member), a staff (Employee_mst) or a borrower name.
-- Numbers and dates come as text ('' = none); dates as yyyy-MM-dd.
ALTER PROCEDURE dbo.sp_Loan_Register_Save
(
    @LoanApprovalID        varchar(50)  = NULL,
    @CompanyID             varchar(50)  = NULL,
    @LoanSerialNo          varchar(50)  = NULL,
    @LoanCategory          varchar(20)  = NULL,
    @MemberID              varchar(50)  = NULL,
    @memberChildID         varchar(50)  = NULL,
    @EmployeeID            varchar(50)  = NULL,
    @BorrowerName          varchar(200) = NULL,
    @BorrowerFatherName    varchar(200) = NULL,
    @BorrowerContact       varchar(200) = NULL,
    @LoanFor               varchar(50)  = NULL,
    @RequestDate           varchar(20)  = NULL,
    @ApprovedOn            varchar(20)  = NULL,
    @RequestAmount         varchar(50)  = NULL,
    @ApprovedAmount        varchar(50)  = NULL,
    @RecoveryStartingMonth varchar(20)  = NULL,
    @InstalmentPlan        varchar(10)  = NULL,
    @InstalmentAmt         varchar(50)  = NULL,
    @CurrentStatus         varchar(100) = NULL,
    @Guarantor1Name        varchar(200) = NULL,
    @Guarantor1Contact     varchar(200) = NULL,
    @Guarantor1Amount      varchar(50)  = NULL,
    @Guarantor2Name        varchar(200) = NULL,
    @Guarantor2Contact     varchar(200) = NULL,
    @Guarantor2Amount      varchar(50)  = NULL,
    @BondPaper             varchar(10)  = NULL,
    @AdvanceCheques        varchar(10)  = NULL,
    @PreviousLoanAmount    varchar(50)  = NULL,
    @Remarks               varchar(500) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @id int = NULLIF(NULLIF(LTRIM(RTRIM(ISNULL(@LoanApprovalID, ''))), ''), '0');
    DECLARE @mid int = NULLIF(NULLIF(LTRIM(RTRIM(ISNULL(@MemberID, ''))), ''), '0');
    DECLARE @cid int = NULLIF(NULLIF(LTRIM(RTRIM(ISNULL(@memberChildID, ''))), ''), '0');
    DECLARE @eid int = NULLIF(NULLIF(LTRIM(RTRIM(ISNULL(@EmployeeID, ''))), ''), '0');
    DECLARE @serial int = NULLIF(NULLIF(LTRIM(RTRIM(ISNULL(@LoanSerialNo, ''))), ''), '0');

    SET @BorrowerName = NULLIF(LTRIM(RTRIM(ISNULL(@BorrowerName, ''))), '');

    IF @mid IS NULL AND @eid IS NULL AND @BorrowerName IS NULL
    BEGIN
        RAISERROR('Choose the borrower: a member, a staff, or type the borrower name.', 16, 1);
        RETURN 1;
    END

    IF @cid IS NOT NULL AND NOT EXISTS (SELECT 1 FROM tb_member_child_det WHERE memberChildId = @cid AND memberId = @mid)
    BEGIN
        RAISERROR('The child does not belong to the chosen member.', 16, 1);
        RETURN 1;
    END

    IF NULLIF(NULLIF(LTRIM(RTRIM(ISNULL(@LoanFor, ''))), ''), '0') IS NULL
    BEGIN
        RAISERROR('Choose what the loan is for.', 16, 1);
        RETURN 1;
    END

    IF @id IS NOT NULL AND NOT EXISTS (SELECT 1 FROM tb_member_loan_det WHERE LoanApprovalID = @id)
    BEGIN
        RAISERROR('This loan does not exist any more.', 16, 1);
        RETURN 1;
    END

    IF @serial IS NOT NULL AND EXISTS (SELECT 1 FROM tb_member_loan_det WHERE LoanSerialNo = @serial AND LoanApprovalID <> ISNULL(@id, 0))
    BEGIN
        RAISERROR('Another loan already has this serial no.', 16, 1);
        RETURN 1;
    END

    IF @serial IS NULL
        SELECT @serial = LoanSerialNo FROM tb_member_loan_det WHERE LoanApprovalID = @id;
    IF @serial IS NULL
        SELECT @serial = ISNULL(MAX(LoanSerialNo), 0) + 1 FROM tb_member_loan_det;

    DECLARE @req datetime = CONVERT(datetime, NULLIF(LTRIM(RTRIM(ISNULL(@RequestDate, ''))), ''), 120);
    DECLARE @app datetime = CONVERT(datetime, NULLIF(LTRIM(RTRIM(ISNULL(@ApprovedOn, ''))), ''), 120);
    DECLARE @rec datetime = CONVERT(datetime, NULLIF(LTRIM(RTRIM(ISNULL(@RecoveryStartingMonth, ''))), ''), 120);

    IF @id IS NULL
    BEGIN
        INSERT INTO tb_member_loan_det
            (CompanyID, TransType, TransDate, MemberID, memberChildID, EmployeeID, LoanCategory, LoanSerialNo,
             BorrowerName, BorrowerFatherName, BorrowerContact, RequestDate, ApprovedOn, LoanFor,
             RequestAmount, ApprovedAmount, RecoveryStartingMonth, InstalmentPlan, InstalmentAmt, CurrentStatus,
             Guarantor1Name, Guarantor1Contact, Guarantor1Amount, Guarantor2Name, Guarantor2Contact, Guarantor2Amount,
             BondPaper, AdvanceCheques, PreviousLoanAmount, Remarks, Locked)
        VALUES
            (@CompanyID, NULL, ISNULL(@app, GETDATE()), @mid, ISNULL(@cid, 0), @eid, NULLIF(@LoanCategory, ''), @serial,
             @BorrowerName, NULLIF(LTRIM(RTRIM(@BorrowerFatherName)), ''), NULLIF(LTRIM(RTRIM(@BorrowerContact)), ''), @req, @app, @LoanFor,
             NULLIF(@RequestAmount, ''), NULLIF(@ApprovedAmount, ''), @rec, NULLIF(@InstalmentPlan, ''), NULLIF(@InstalmentAmt, ''), NULLIF(LTRIM(RTRIM(@CurrentStatus)), ''),
             NULLIF(LTRIM(RTRIM(@Guarantor1Name)), ''), NULLIF(LTRIM(RTRIM(@Guarantor1Contact)), ''), NULLIF(@Guarantor1Amount, ''),
             NULLIF(LTRIM(RTRIM(@Guarantor2Name)), ''), NULLIF(LTRIM(RTRIM(@Guarantor2Contact)), ''), NULLIF(@Guarantor2Amount, ''),
             NULLIF(@BondPaper, ''), NULLIF(@AdvanceCheques, ''), NULLIF(@PreviousLoanAmount, ''), NULLIF(LTRIM(RTRIM(@Remarks)), ''), 1);

        SET @id = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE tb_member_loan_det SET
            MemberID = @mid, memberChildID = ISNULL(@cid, 0), EmployeeID = @eid, LoanCategory = NULLIF(@LoanCategory, ''), LoanSerialNo = @serial,
            BorrowerName = @BorrowerName, BorrowerFatherName = NULLIF(LTRIM(RTRIM(@BorrowerFatherName)), ''), BorrowerContact = NULLIF(LTRIM(RTRIM(@BorrowerContact)), ''),
            RequestDate = @req, ApprovedOn = @app, LoanFor = @LoanFor,
            RequestAmount = NULLIF(@RequestAmount, ''), ApprovedAmount = NULLIF(@ApprovedAmount, ''), RecoveryStartingMonth = @rec,
            InstalmentPlan = NULLIF(@InstalmentPlan, ''), InstalmentAmt = NULLIF(@InstalmentAmt, ''), CurrentStatus = NULLIF(LTRIM(RTRIM(@CurrentStatus)), ''),
            Guarantor1Name = NULLIF(LTRIM(RTRIM(@Guarantor1Name)), ''), Guarantor1Contact = NULLIF(LTRIM(RTRIM(@Guarantor1Contact)), ''), Guarantor1Amount = NULLIF(@Guarantor1Amount, ''),
            Guarantor2Name = NULLIF(LTRIM(RTRIM(@Guarantor2Name)), ''), Guarantor2Contact = NULLIF(LTRIM(RTRIM(@Guarantor2Contact)), ''), Guarantor2Amount = NULLIF(@Guarantor2Amount, ''),
            BondPaper = NULLIF(@BondPaper, ''), AdvanceCheques = NULLIF(@AdvanceCheques, ''), PreviousLoanAmount = NULLIF(@PreviousLoanAmount, ''),
            Remarks = NULLIF(LTRIM(RTRIM(@Remarks)), '')
        WHERE LoanApprovalID = @id;

        -- the payments carry the member of the loan
        UPDATE tb_member_loan_payment SET MemberID = @mid WHERE LoanApprovalID = @id AND ISNULL(MemberID, 0) <> ISNULL(@mid, 0);
    END

    SELECT LoanApprovalID = @id;
END
GO

IF OBJECT_ID('dbo.sp_Loan_Register_Delete', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Loan_Register_Delete AS RETURN 0');
GO
-- Delete a loan; refused while it has payments / recoveries (delete those first on the Payment / Recovery page).
ALTER PROCEDURE dbo.sp_Loan_Register_Delete
(
    @LoanApprovalID varchar(50)
)
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM tb_member_loan_payment WHERE CONVERT(varchar(20), LoanApprovalID) = @LoanApprovalID)
    BEGIN
        RAISERROR('This loan has payments / recoveries: delete them first (Payment / Recovery page).', 16, 1);
        RETURN 1;
    END

    DELETE FROM tb_member_loan_det WHERE CONVERT(varchar(20), LoanApprovalID) = @LoanApprovalID;
    SELECT Deleted = @@ROWCOUNT;
END
GO

IF OBJECT_ID('dbo.sp_Loan_Register_Lookups', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Loan_Register_Lookups AS RETURN 0');
GO
-- @What = members: active members (id, "no - name s/o father")
--         staff:   active staff of Employee_mst + any staff already on a loan
--         children: children of @MemberID
ALTER PROCEDURE dbo.sp_Loan_Register_Lookups
(
    @CompanyID varchar(50) = NULL,
    @What      varchar(20),
    @MemberID  varchar(50) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    IF @What = 'members'
        SELECT memberId, Text = ISNULL(MemberShipNo, '') + ' - ' + ISNULL(MemberName, '') + ISNULL(' s/o ' + NULLIF(LTRIM(RTRIM(MemberFatherName)), ''), '')
        FROM tb_member_mst
        WHERE ISNULL(Del, '0') = '0' AND (CompanyID = @CompanyID OR ISNULL(@CompanyID, '') IN ('', '0'))
        ORDER BY MemberName, MemberShipNo;

    IF @What = 'staff'
        SELECT EmpId, Text = ISNULL(EmpName, '') + ISNULL(' s/o ' + NULLIF(LTRIM(RTRIM(FatherName)), ''), '') + ISNULL(' (' + NULLIF(LTRIM(RTRIM(Designation)), '') + ')', '')
        FROM Employee_mst
        WHERE (ISNULL(Del, 0) = 0 AND ISNULL(IsActive, 0) = 1)
           OR EmpId IN (SELECT EmployeeID FROM tb_member_loan_det WHERE EmployeeID IS NOT NULL)
        ORDER BY EmpName;

    IF @What = 'children'
        SELECT memberChildId, Text = ChildName
        FROM tb_member_child_det
        WHERE CONVERT(varchar(20), memberId) = @MemberID
        ORDER BY ChildName;
END
GO

IF OBJECT_ID('dbo.sp_Loan_Report_Monthly', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Loan_Report_Monthly AS RETURN 0');
GO
-- Paid (loan issued) and received (recovery) per loan and month between @DateFrom and @DateTo,
-- plus one row per loan with MonthStart NULL = everything before @DateFrom (the opening balance).
-- @LoanApprovalID: one loan ('' = all).
ALTER PROCEDURE dbo.sp_Loan_Report_Monthly
(
    @CompanyID      varchar(50) = NULL,
    @DateFrom       datetime,
    @DateTo         datetime,
    @LoanApprovalID varchar(50) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    SET @LoanApprovalID = LTRIM(RTRIM(ISNULL(@LoanApprovalID, '')));

    DECLARE @from datetime = CONVERT(datetime, CONVERT(date, @DateFrom));
    DECLARE @to   datetime = DATEADD(DAY, 1, CONVERT(datetime, CONVERT(date, @DateTo)));

    SELECT p.LoanApprovalID,
           MonthStart = CASE WHEN p.TransDate < @from THEN NULL ELSE DATEADD(MONTH, DATEDIFF(MONTH, 0, p.TransDate), 0) END,
           Paid = SUM(ISNULL(p.Credit, 0)), Received = SUM(ISNULL(p.Debit, 0))
    FROM tb_member_loan_payment p
    JOIN tb_member_loan_det d ON d.LoanApprovalID = p.LoanApprovalID
    WHERE p.TransDate < @to
      AND (d.CompanyID = @CompanyID OR ISNULL(@CompanyID, '') IN ('', '0'))
      AND (@LoanApprovalID IN ('', '0') OR CONVERT(varchar(20), p.LoanApprovalID) = @LoanApprovalID)
    GROUP BY p.LoanApprovalID, CASE WHEN p.TransDate < @from THEN NULL ELSE DATEADD(MONTH, DATEDIFF(MONTH, 0, p.TransDate), 0) END
    ORDER BY p.LoanApprovalID, 2;
END
GO

/* ---- 5 menu entries ---- */
IF OBJECT_ID('tempdb..#menu') IS NOT NULL DROP TABLE #menu;
CREATE TABLE #menu (ForMenu varchar(100), MenuName varchar(100), CopyFrom varchar(100));
INSERT INTO #menu VALUES ('LoanRegister.aspx', 'Loan Register', 'MemberList.aspx'),
                         ('LoanReports.aspx', 'Loan Reports', 'MembersLedger.aspx');

DECLARE @f varchar(100), @n varchar(100), @c varchar(100);
DECLARE @cols nvarchar(max), @sel nvarchar(max), @sql nvarchar(max);

SELECT @cols = STUFF((SELECT ', ' + QUOTENAME(c.name) FROM sys.columns c
                      WHERE c.object_id = OBJECT_ID('dbo.User_RoleAccessDetail') AND c.is_identity = 0 AND c.is_computed = 0
                        AND c.name <> 'RoleAccessMasterId' ORDER BY c.column_id FOR XML PATH('')), 1, 2, ''),
       @sel  = STUFF((SELECT ', d.' + QUOTENAME(c.name) FROM sys.columns c
                      WHERE c.object_id = OBJECT_ID('dbo.User_RoleAccessDetail') AND c.is_identity = 0 AND c.is_computed = 0
                        AND c.name <> 'RoleAccessMasterId' ORDER BY c.column_id FOR XML PATH('')), 1, 2, '');

DECLARE m CURSOR LOCAL FAST_FORWARD FOR SELECT ForMenu, MenuName, CopyFrom FROM #menu;
OPEN m;
FETCH NEXT FROM m INTO @f, @n, @c;
WHILE @@FETCH_STATUS = 0
BEGIN
    IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = @c)
        RAISERROR('%s not found in User_RoleAccessMaster - menu entry %s NOT added.', 16, 1, @c, @f);
    ELSE
    BEGIN
        INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
        SELECT @n, @f, '', '', '', s.GroupName, ISNULL(s.Sort, 0) + 1, s.CompanyID
        FROM dbo.User_RoleAccessMaster s
        WHERE s.ForMenu = @c
          AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = @f AND x.CompanyID = s.CompanyID);

        SET @sql = N'
        INSERT INTO dbo.User_RoleAccessDetail (RoleAccessMasterId, ' + @cols + N')
        SELECT n.RoleAccessMasterId, ' + @sel + N'
        FROM dbo.User_RoleAccessMaster n
        JOIN dbo.User_RoleAccessMaster s ON s.ForMenu = @c AND s.CompanyID = n.CompanyID
        JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = s.RoleAccessMasterId
        WHERE n.ForMenu = @f
          AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                          WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
        EXEC sys.sp_executesql @sql, N'@c varchar(100), @f varchar(100)', @c = @c, @f = @f;
    END

    FETCH NEXT FROM m INTO @f, @n, @c;
END
CLOSE m;
DEALLOCATE m;
DROP TABLE #menu;
GO

-- check
SELECT m.ForMenu, m.MenuName, m.GroupName, m.CompanyID, COUNT(d.RoleId) AS Roles
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu IN ('MemberList.aspx', 'LoanRegister.aspx', 'MembersLedger.aspx', 'LoanReports.aspx')
GROUP BY m.ForMenu, m.MenuName, m.GroupName, m.CompanyID;
GO

SET NOEXEC OFF;
GO


/* ################################################################
   PART: 26 Loan.xlsx import (once)   (source file: loan_import_excel.sql)
   ################################################################ */
/* ==========================================================================
   Loan import from Loan.xlsx (sheets Loan Issued, Loan Rcvd, Guarantors) - run ONCE, after SQL/loan_register.sql
   Run on the website database (KSVJClone). Safe to run again: when the backup tables below already exist the
   import has been done and nothing is changed.

   What it does (one transaction, everything or nothing):
     1  backs up the current loans:  tb_member_loan_det_bak_20261028, tb_member_loan_payment_bak_20261028
     2  removes ALL current loans and their payments / recoveries (Excel is the source of truth - decided 2026-10-28)
     3  adds the 42 loans of Loan.xlsx (serial 1-42; the test row 44 "555" is skipped) with borrower, category,
        guarantors, status, bond paper, advance cheques and the "Previous" amount (older loan settled before July 2021)
     4  adds every monthly amount: Loan Issued -> payment to the borrower (Credit), Loan Rcvd -> recovery (Debit),
        dated the 1st of the month; the "Opening Balance" column of Loan Issued is dated 30-Jun-2021
   Borrowers are linked to members by MEMBERSHIP NO (same on every database) and, for a student, the child name.
   Not linked (kept by name only): the 4 staff, Hamza Usman, Yameen Asif, Samina Noman, Amin Noor Muhammad.
   Totals after the import: paid 12,247,209  received 9,597,541  balance 2,649,668 (= Loan.xlsx balance; paid and
   received are 350,000 above the sheet because Salman's 350,000 loan of June 2024 was netted out in the sheet).
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH('dbo.tb_member_loan_det', 'LoanSerialNo') IS NULL
BEGIN
    RAISERROR('Run SQL/loan_register.sql first (new loan columns are missing). Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.tb_member_loan_det_bak_20261028', 'U') IS NOT NULL
BEGIN
    PRINT 'Loan.xlsx import was already done (backup table tb_member_loan_det_bak_20261028 exists). Nothing was changed.';
    SET NOEXEC ON;
END
GO

SET XACT_ABORT ON;
BEGIN TRAN;

SELECT * INTO dbo.tb_member_loan_det_bak_20261028 FROM dbo.tb_member_loan_det;
SELECT * INTO dbo.tb_member_loan_payment_bak_20261028 FROM dbo.tb_member_loan_payment;

CREATE TABLE #b (Serial int PRIMARY KEY, Name varchar(200), Father varchar(200), Contact varchar(200), Category varchar(20),
                 MemberShipNo varchar(50), ChildName varchar(200), PrevAmt numeric(18,2),
                 G1 varchar(200), G1Contact varchar(200), G1Amt numeric(18,2), G2 varchar(200), G2Contact varchar(200), G2Amt numeric(18,2),
                 Status varchar(100), Bond varchar(10), AdvChq varchar(10), MemberID int NULL, ChildID int NULL);
INSERT INTO #b (Serial, Name, Father, Contact, Category, MemberShipNo, ChildName, PrevAmt, G1, G1Contact, G1Amt, G2, G2Contact, G2Amt, Status, Bond, AdvChq)
VALUES
    (1, 'Khair Muhammad (G. Y)', NULL, NULL, 'Staff', NULL, NULL, 10000, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),
    (2, 'Salman Yaseen', NULL, '0333-2208948', 'Staff', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),
    (3, 'M. Iqbal Halai', NULL, '0300-2841464', 'Staff', NULL, NULL, 40000, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),
    (4, 'Sarfraz Tahir', NULL, '0300-2782544', 'Staff', NULL, NULL, 25000, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),
    (5, 'Touseef Abdullah', 'Abdullah', '0334-3677023', 'H.E.', '0006-000659', NULL, 137000, 'M. Yousuf Ayub Bin Ayub', '0300-2390886', NULL, 'Abid Ahmed (karim sanitry)', '0333-2104708', NULL, 'Completed & Working', 'No', NULL),
    (6, 'Asad Haroon', 'M. Haroon', '0341-0201407', 'H.E.', '0092-000529', NULL, 426200, 'Shaukat Ali Suleman', '0333-2200990', NULL, 'Arif Ghaffar (Ghat Wala)', '0321-9212215', NULL, 'Completed & Working', 'Yes', NULL),
    (7, 'Atiqa Ayub', 'Fahim Vohra', '0331-2533283', 'H.E.', '0046-000031', 'ATIQA', NULL, 'Muhammad Arif (Bhurya)', '0332-2000878', NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Completed & Working', 'Yes', NULL),
    (8, 'Nighat Shahid', 'M. Shahid', '0323-2555476', 'H.E.', '0061-000046', 'NIGHAT', 437893, 'Abdul Rasheed (China Lace)', '0302-2774174 / 0335-2513387', NULL, 'M. Rufi Ashraf (Moosa)', '0300-3361970', NULL, 'Completed & Working', 'Yes', NULL),
    (9, 'Sadia Ibrahim', 'M. Ibrahim', '0321-2015053', 'H.E.', '0051-000654', 'SADIA', 59500, 'Saleem Rangooni (U.S.A)', '+1(773)988-4222', NULL, 'Muhammad Iqbal Ayub', '0332-8255859', NULL, 'Dropped & Working', 'No', NULL),
    (10, 'Hammad Ilyas', 'M. Ilyas', '0321-3622058', 'H.E.', '0002-000747', NULL, NULL, 'M. Iqbal Abdul Aziz', '0331-3591846', NULL, 'Imran Tahir Omerson', '0321-8299344, 0321-8299344', NULL, 'Dropped & Working', 'No', NULL),
    (11, 'Hamza Usman', NULL, '0331-0275811', 'H.E.', NULL, NULL, 25700, 'Rizwan Rehman', '0321-2660650, 0321-2660650', NULL, 'Abdul Aziz Ibrahim', NULL, NULL, 'Dropped & Working', 'No', NULL),
    (12, 'Iqra Hanif', 'M. Hanif', '0343-3650089', 'H.E.', '0051-000247', 'IQRA', NULL, 'Muhammad Arif (Bhurya)', '0332-2000878', NULL, 'Zikar Abdul Karim (A.K.T)', '0334-3164718', NULL, 'Completed & Working', 'No', NULL),
    (13, 'Faiz-ur-Rehman Usman', 'M. Usman', '0336-0896126', 'H.E.', '0057-000650', NULL, 338500, 'Rizwan Rehman', '0321-2660650, 0321-2660650', NULL, 'Riaz-ur-Rehman', '0300-3348843, 0300-3348843', NULL, 'Completed & Working', 'No', NULL),
    (14, 'Tasneem Rafiq', 'M. Rafiq', '0323-2271130', 'H.E.', '0152-000793', NULL, 28000, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Razzak A. Ghani (Lahori)', '0333-2257979', NULL, 'Completed & Working', 'No', NULL),
    (15, 'Bushra Hanif', 'M. Hanif', '0317-6000388', 'H.E.', '0051-000247', 'BUSHRA', NULL, 'Muhammad Arif (Bhurya)', '0332-2000878', NULL, 'Zikar Abdul Karim (A.K.T)', '0334-3164718', NULL, 'Completed & Working', 'No', NULL),
    (16, 'Hamza Ilyas', 'M. Ilyas', '0312-6707306', 'H.E.', '0039-000800', NULL, NULL, 'Hafiz Muhammad Qasim', '0334-8056031', NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Completed & Working', 'No', NULL),
    (17, 'Anas Saleem', 'M. Saleem', '0331-2838033', 'H.E.', '0063-000822', NULL, NULL, 'Muhammad Rafiq Muhammad', '0334-3802307', NULL, 'Arif Ghaffar (Ghat Wala)', '0321-9212215', NULL, 'Completed & Working', 'No', NULL),
    (18, 'Khizar Ibrahim', 'M. Ebrahim', '0324-2194800', 'H.E.', '0119-000856', NULL, NULL, 'Imran Siddique', '0330-2083061', NULL, 'A. Haseeb M. Yousuf', '0331-2332896', NULL, 'Completed & Working', 'No', NULL),
    (19, 'Hassan M. Ali', 'Muhammad Ali', '0300-9210092', 'H.E.', '0112-001096', NULL, NULL, 'M. Yousuf Abdul Aziz', '0300-9669455 / 0300-9281036', NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Completed & Working', 'Yes', NULL),
    (20, 'Yameen Asif', 'M. Asif', '0311-1040367', 'H.E.', NULL, NULL, NULL, 'M. Qasim Abdul Karim', '+2583328238457', NULL, 'Nadeem Noor (Thalla)', '+258846173118', NULL, 'Completed & Working', 'Yes', NULL),
    (21, 'Jawwad Saleem', 'M. Saleem', '0323-2019317, 0312-1254800', 'H.E.', '0092-000830', NULL, 79500, 'Arif Ghaffar (Ghat Wala)', '0321-9212215', NULL, 'Muhammad Afzal', '0300-9220059', NULL, 'Complete', NULL, NULL),
    (22, 'Arfeen Gul', 'Abdul Wahab', '0334-3022321', 'H.E.', '0051-000204', 'AFREEN', NULL, 'Abdullah M. Siddique', NULL, NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Completed & Working', NULL, NULL),
    (23, 'Emaan Sharif', 'Sharif', '0314-2776452', 'H.E.', '0018-000249', 'EMMAN', 350000, 'Abdul Rasheed (China Lace)', '0302-2774174 / 0335-2513387', NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Studying', NULL, NULL),
    (24, 'Samina Noman', NULL, NULL, 'Wasahat', NULL, NULL, 110000, NULL, NULL, NULL, NULL, NULL, NULL, 'Complete', NULL, NULL),
    (25, 'Abdul Wahid Pippri', NULL, '0300-7068385', 'Member', '0108-000791', NULL, 200000, 'M. Saleem Ghumti', NULL, NULL, 'M. Arif Ghumti', NULL, NULL, NULL, NULL, 'Yes'),
    (26, 'M. ALI PATEL', NULL, '0322-2863372, 0330-2388540', 'Member', '0050-000651', NULL, NULL, 'M. Arif Bhuriya', '0332-2000878', NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, NULL, NULL, NULL),
    (27, 'Siddiq Babla', NULL, '0316-2534508 / 0315-2197366', 'Member', '0109-000270', NULL, 35000, 'M. Sohail Nazeer', '0322-2138455', NULL, 'M. Rafiq Babla', '0345-2416659', NULL, 'Complete', NULL, NULL),
    (28, 'Hunain Shafi', NULL, '0316-0029889', 'Member', '0072-000476', NULL, 10000, 'Arif Ghaffar (Ghat Wala)', '0321-9212215', NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Complete', NULL, NULL),
    (29, 'Saleem Mamsa', NULL, '0312-8573001', 'Member', '0061-000208', NULL, 25000, 'Arif Ghaffar (Ghat Wala)', '0321-9212215', NULL, 'M. Siddiq Younus', NULL, NULL, 'Complete', NULL, NULL),
    (30, 'Irfan Ebrahim', NULL, '0321-3097677, 0322-8284288', 'Member', '0002-000219', NULL, 417500, 'M. Ali Junagarh Wala J', '0300-2351433', NULL, 'M. Javed Basini', '0300-8221162', NULL, 'Complete', NULL, NULL),
    (31, 'Khalid Saeed Burmi', NULL, '0300-2444806', 'Member', '0158-000041', NULL, 120000, 'Salim A. Shakoor Rangoni', '+1(773)988-4222', NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Complete', NULL, NULL),
    (32, 'Adil Ibrahim', NULL, '0321-2574104', 'Member', '0120-000353', NULL, 60000, 'Arif A. Ghaffar', '0321-9212215', NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Complete', NULL, NULL),
    (33, 'Usman Burmi', NULL, '0336-7767116 / 0326-2265505', 'Member', '0158-001106', NULL, NULL, 'Muhammad Sharif', '0333-2149719', NULL, 'Muhammad Ayub', '0313-2244871', NULL, NULL, NULL, 'Yes'),
    (34, 'Mrs. Anum Raza', 'Raza Aden Wala', '0323-2619751', 'H.E.', '0170-000572', NULL, NULL, 'Muhammad Naveed Yousuf', '0300-2300855', NULL, 'Muhammad Abid', '0322-3142349', NULL, 'Completed & Working', NULL, NULL),
    (35, 'Mr. Fahad Abdul Ghaffar', 'A. Ghaffar', '0349-2522958', 'H.E.', '0044-001059', NULL, NULL, 'Omair Omerson', '0333-2171999', NULL, 'Arif Ghaffar (Ghat Wala)', '0321-9212215', NULL, 'Studying', NULL, NULL),
    (36, 'Mr. Amin Noor Muhammad', 'Noor Muhammad', NULL, 'Member', NULL, NULL, 12000, NULL, NULL, NULL, NULL, NULL, NULL, 'Complete', NULL, NULL),
    (37, 'Maryam A. Razzak', 'Abdul Razzak', '0331-8468364 / 0335-7584565', 'H.E.', '0144-000674', NULL, NULL, 'M. Ebrahim Ali Muhammad', '0300-2599913', NULL, 'Arif (A.K.T)', '+971-506451870', NULL, 'Studying', NULL, 'Yes'),
    (38, 'Mr. Hassan Omer', NULL, '0306-2134273, 0332-3709597', 'H.E.', '0006-000821', NULL, NULL, NULL, NULL, NULL, 'Farooq Ayub', NULL, NULL, 'Studying', NULL, 'Yes'),
    (39, 'Talha Anwar (Farah)', 'Anwar Hussain', '0345-2507741 / 0330-2944866 (Farah)', 'Member', '0085-000517', NULL, NULL, 'Muhammad Swaleh', '0333-3581238', NULL, 'Faisal Anwar PTWA', '0345-2060342', NULL, NULL, NULL, 'Yes'),
    (40, 'Ayesha', 'Muhammad Asif', '0335-1351543', 'H.E.', '0098-000789', 'AYESHA TAIYAB', NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Arif Ghaffar (Ghat Wala)', '0321-9212215', 400000, 'Studying', NULL, NULL),
    (41, 'Saqib Ilyas', 'Muhammad Ilyas', '0343-2660637', 'H.E.', '0002-001221', NULL, NULL, 'Ibrahim Gandhi', '0300-9214334', NULL, 'Muhammad Ali A. Aziz', '0345-2743454', NULL, 'Studying', NULL, NULL),
    (42, 'Abdul Kareem', 'Muhammad Ilyas', '0310-3006747', 'H.E.', '0051-001158', NULL, NULL, 'Shahid A. Ghaffar', '0345-2889906', 400000, 'Abdullah Dhaka Wala', '0336-9224741', 400000, 'Studying', NULL, NULL);

CREATE TABLE #t (Serial int, Kind char(1), MonthIdx int, Amount numeric(18,2));     -- MonthIdx 0 = July 2021, -1 = opening balance
INSERT INTO #t (Serial, Kind, MonthIdx, Amount)
VALUES
    (1,'I',35,9000),(1,'I',39,9000),(1,'I',41,9000),(1,'I',44,9000),(1,'I',48,9000),(1,'I',51,15000),(1,'I',54,15000),(1,'I',57,15000),(1,'I',60,15000),(1,'I',63,15000),(2,'I',35,350000),(2,'I',63,160000),
    (3,'I',35,170000),(3,'I',47,100000),(7,'I',-1,269600),(10,'I',-1,354100),(12,'I',-1,536475),(12,'I',0,29800),(12,'I',4,73500),(12,'I',9,66600),(15,'I',-1,229325),(15,'I',0,31100),(15,'I',4,76750),(15,'I',9,86450),
    (15,'I',14,45650),(15,'I',19,79000),(15,'I',22,79000),(15,'I',25,32000),(15,'I',28,68200),(15,'I',33,52150),(16,'I',-1,182146),(16,'I',0,123861),(16,'I',11,135647),(16,'I',24,172612),(17,'I',-1,209925),(17,'I',4,71900),
    (17,'I',19,94000),(17,'I',22,79000),(17,'I',28,84250),(17,'I',33,67900),(18,'I',-1,117550),(18,'I',2,76750),(18,'I',7,76750),(18,'I',14,45650),(18,'I',18,79000),(18,'I',24,98700),(18,'I',25,42000),(18,'I',28,84250),
    (19,'I',-1,185500),(19,'I',3,140000),(19,'I',7,140000),(19,'I',14,140000),(19,'I',19,143000),(19,'I',26,143000),(19,'I',31,140000),(19,'I',37,140000),(19,'I',43,145750),(19,'I',49,145750),(20,'I',1,193000),(22,'I',14,138050),
    (22,'I',19,108050),(22,'I',26,112300),(23,'I',32,150000),(23,'I',52,84215),(23,'I',59,184523),(25,'I',42,500000),(26,'I',25,70000),(28,'I',5,120000),(33,'I',22,500000),(34,'I',22,180000),(34,'I',23,30000),(34,'I',25,50000),
    (35,'I',26,71555),(35,'I',28,92360),(35,'I',35,85330),(35,'I',40,110400),(35,'I',44,116700),(35,'I',50,40500),(35,'I',52,96700),(35,'I',56,86325),(37,'I',36,87800),(37,'I',38,84000),(37,'I',43,84000),(37,'I',48,84000),
    (37,'I',54,84000),(38,'I',37,39980),(38,'I',39,103200),(38,'I',43,122700),(38,'I',48,42300),(38,'I',51,93630),(39,'I',40,1500000),(40,'I',46,174000),(41,'I',53,46000),(41,'I',56,98000),(41,'I',60,48000),(42,'I',55,100000),
    (42,'I',58,21000),(1,'R',36,3000),(1,'R',37,3000),(1,'R',38,3000),(1,'R',39,3000),(1,'R',40,3000),(1,'R',41,3000),(1,'R',42,3000),(1,'R',43,3000),(1,'R',44,3000),(1,'R',45,3000),(1,'R',46,3000),
    (1,'R',47,3000),(1,'R',48,3000),(1,'R',49,3000),(1,'R',50,3000),(1,'R',51,5000),(1,'R',52,5000),(1,'R',53,5000),(1,'R',54,5000),(1,'R',55,5000),(1,'R',56,5000),(1,'R',57,5000),(1,'R',58,5000),
    (1,'R',59,5000),(1,'R',60,5000),(1,'R',61,5000),(1,'R',62,5000),(1,'R',63,5000),(2,'R',36,15000),(2,'R',37,15000),(2,'R',38,15000),(2,'R',39,15000),(2,'R',40,15000),(2,'R',41,15000),(2,'R',42,15000),
    (2,'R',43,15000),(2,'R',44,15000),(2,'R',45,15000),(2,'R',46,15000),(2,'R',47,15000),(2,'R',48,15000),(2,'R',49,10000),(2,'R',50,10000),(2,'R',51,15000),(2,'R',52,15000),(2,'R',53,15000),(2,'R',54,15000),
    (2,'R',55,15000),(2,'R',56,15000),(2,'R',57,15000),(2,'R',58,15000),(2,'R',59,15000),(3,'R',36,10000),(3,'R',37,10000),(3,'R',38,10000),(3,'R',39,10000),(3,'R',40,10000),(3,'R',41,10000),(3,'R',42,10000),
    (3,'R',43,10000),(3,'R',44,10000),(3,'R',45,10000),(3,'R',46,10000),(3,'R',47,10000),(3,'R',48,10000),(3,'R',49,10000),(3,'R',50,10000),(3,'R',51,10000),(3,'R',52,10000),(3,'R',56,5000),(3,'R',57,5000),
    (3,'R',58,5000),(3,'R',59,5000),(3,'R',60,5000),(3,'R',61,5000),(3,'R',62,5000),(3,'R',63,5000),(7,'R',5,5000),(7,'R',6,5000),(7,'R',7,5000),(7,'R',8,5000),(7,'R',9,5000),(7,'R',10,10000),
    (7,'R',11,10000),(7,'R',12,10000),(7,'R',13,10000),(7,'R',14,10000),(7,'R',15,10000),(7,'R',16,10000),(7,'R',17,10000),(7,'R',18,10000),(7,'R',20,10000),(7,'R',21,10000),(7,'R',22,10000),(7,'R',23,5000),
    (7,'R',24,5000),(7,'R',25,10000),(7,'R',26,10000),(7,'R',27,10000),(7,'R',28,5000),(7,'R',29,10000),(7,'R',30,10000),(7,'R',31,10000),(7,'R',32,10000),(7,'R',33,5000),(7,'R',34,10000),(7,'R',35,4600),
    (7,'R',36,10000),(7,'R',37,10000),(10,'R',5,10000),(10,'R',6,10000),(10,'R',7,15000),(10,'R',8,10000),(10,'R',9,5000),(10,'R',10,15000),(10,'R',11,10000),(10,'R',12,10000),(10,'R',14,10000),(10,'R',16,20000),
    (10,'R',18,20000),(10,'R',19,9100),(10,'R',20,10000),(10,'R',21,10000),(10,'R',22,10000),(10,'R',24,20000),(10,'R',26,20000),(10,'R',28,20000),(10,'R',30,20000),(10,'R',32,20000),(10,'R',33,20000),(10,'R',36,30000),
    (10,'R',39,30000),(12,'R',3,5000),(12,'R',4,5000),(12,'R',6,5000),(12,'R',7,10000),(12,'R',8,10000),(12,'R',9,10000),(12,'R',10,10000),(12,'R',17,10000),(12,'R',18,10000),(12,'R',19,10000),(12,'R',20,10000),
    (12,'R',21,10000),(12,'R',22,10000),(12,'R',23,10000),(12,'R',26,15000),(12,'R',27,5000),(12,'R',28,5000),(12,'R',29,5000),(12,'R',31,20000),(12,'R',32,10000),(12,'R',33,10000),(12,'R',34,10000),(12,'R',35,10000),
    (12,'R',36,10000),(12,'R',37,10000),(12,'R',38,10000),(12,'R',39,10000),(12,'R',40,10000),(12,'R',41,10000),(12,'R',42,10000),(12,'R',43,10000),(12,'R',44,10000),(12,'R',45,10000),(12,'R',46,10000),(12,'R',47,20000),
    (12,'R',49,10000),(12,'R',50,10000),(12,'R',51,10000),(12,'R',52,10000),(12,'R',53,10000),(12,'R',54,10000),(12,'R',55,10000),(12,'R',56,10000),(12,'R',57,10000),(12,'R',58,10000),(12,'R',59,10000),(12,'R',60,10000),
    (12,'R',61,10000),(12,'R',62,10000),(12,'R',63,10000),(15,'R',27,5000),(15,'R',28,5000),(15,'R',29,5000),(15,'R',30,5000),(15,'R',31,5000),(15,'R',32,5000),(15,'R',33,5000),(15,'R',34,8000),(15,'R',35,8000),
    (15,'R',36,8000),(15,'R',37,10000),(15,'R',38,10000),(15,'R',39,10000),(15,'R',40,10000),(15,'R',41,10000),(15,'R',42,10000),(15,'R',43,10000),(15,'R',44,10000),(15,'R',45,10000),(15,'R',46,10000),(15,'R',47,10000),
    (15,'R',48,10000),(15,'R',49,10000),(15,'R',50,10000),(15,'R',51,10000),(15,'R',52,10000),(15,'R',53,10000),(15,'R',54,15000),(15,'R',55,15000),(15,'R',56,15000),(15,'R',57,15000),(15,'R',58,15000),(15,'R',59,25000),
    (15,'R',60,25000),(15,'R',61,25000),(15,'R',62,25000),(15,'R',63,25000),(16,'R',10,25000),(16,'R',12,10000),(16,'R',13,10000),(16,'R',14,5000),(16,'R',15,10000),(16,'R',16,10000),(16,'R',17,10000),(16,'R',18,10000),
    (16,'R',19,10000),(16,'R',20,10000),(16,'R',21,10000),(16,'R',22,10000),(16,'R',23,11654),(16,'R',24,12612),(16,'R',25,10000),(16,'R',26,10000),(16,'R',27,10000),(16,'R',28,10000),(16,'R',29,10000),(16,'R',30,10000),
    (16,'R',31,10000),(16,'R',32,10000),(16,'R',33,10000),(16,'R',34,10000),(16,'R',35,10000),(16,'R',36,10000),(16,'R',37,10000),(16,'R',38,10000),(16,'R',39,10000),(16,'R',40,10000),(16,'R',41,10000),(16,'R',42,10000),
    (16,'R',43,10000),(16,'R',44,10000),(16,'R',45,10000),(16,'R',46,10000),(16,'R',47,10000),(16,'R',48,10000),(16,'R',49,10000),(16,'R',50,10000),(16,'R',51,10000),(16,'R',52,10000),(16,'R',53,10000),(16,'R',54,10000),
    (16,'R',55,10000),(16,'R',56,10000),(16,'R',57,10000),(16,'R',58,10000),(16,'R',59,10000),(16,'R',60,10000),(16,'R',61,10000),(16,'R',62,10000),(16,'R',63,30000),(17,'R',27,20000),(17,'R',28,10000),(17,'R',29,15000),
    (17,'R',30,15000),(17,'R',31,20000),(17,'R',32,20075),(17,'R',33,25000),(17,'R',34,25000),(17,'R',35,25000),(17,'R',36,25000),(17,'R',37,25000),(17,'R',38,25000),(17,'R',39,25000),(17,'R',40,25000),(17,'R',41,25000),
    (17,'R',42,25000),(17,'R',43,25000),(17,'R',44,25000),(17,'R',45,25000),(17,'R',46,25000),(17,'R',47,25000),(17,'R',48,20000),(17,'R',49,25000),(17,'R',50,25000),(17,'R',51,25000),(17,'R',52,25000),(17,'R',53,11900),
    (18,'R',8,76000),(18,'R',10,50000),(18,'R',18,20000),(18,'R',24,55000),(18,'R',29,35000),(18,'R',34,30000),(18,'R',35,10000),(18,'R',36,10000),(18,'R',40,20000),(18,'R',41,20000),(18,'R',42,15000),(18,'R',43,25000),
    (18,'R',44,20000),(18,'R',45,20000),(18,'R',46,20000),(18,'R',47,20000),(18,'R',48,20000),(18,'R',49,20000),(18,'R',50,20000),(18,'R',51,30000),(18,'R',52,30000),(18,'R',53,30000),(18,'R',54,24650),(19,'R',0,92750),
    (19,'R',7,70000),(19,'R',14,70000),(19,'R',37,10000),(19,'R',38,10000),(19,'R',39,10000),(19,'R',40,10000),(19,'R',41,10000),(19,'R',42,10000),(19,'R',43,10000),(19,'R',44,10000),(19,'R',45,10000),(19,'R',46,10000),
    (19,'R',47,10000),(19,'R',48,10000),(19,'R',49,10000),(19,'R',50,10000),(19,'R',51,10000),(19,'R',52,10000),(19,'R',53,10000),(19,'R',54,10000),(19,'R',55,10000),(19,'R',56,25000),(19,'R',57,25000),(19,'R',58,20000),
    (19,'R',59,20000),(19,'R',60,20000),(19,'R',61,20000),(19,'R',62,20000),(19,'R',63,20000),(20,'R',30,10000),(20,'R',31,10000),(20,'R',32,10000),(20,'R',34,20000),(20,'R',35,10000),(20,'R',36,10000),(20,'R',37,10000),
    (20,'R',38,10000),(20,'R',39,10000),(20,'R',47,13500),(20,'R',48,13500),(20,'R',49,13500),(20,'R',50,13500),(20,'R',51,13500),(20,'R',52,13500),(20,'R',53,12000),(22,'R',15,15000),(22,'R',16,15000),(22,'R',17,15000),
    (22,'R',18,15000),(22,'R',19,15000),(22,'R',20,15000),(22,'R',21,15000),(22,'R',22,15000),(22,'R',23,15000),(22,'R',24,15000),(22,'R',25,15000),(22,'R',26,15000),(22,'R',27,15000),(22,'R',28,15000),(22,'R',29,15000),
    (22,'R',30,15000),(22,'R',31,15000),(22,'R',32,15000),(22,'R',33,15000),(22,'R',34,15000),(22,'R',35,15000),(22,'R',36,15000),(22,'R',37,15000),(22,'R',38,13400),(23,'R',33,10000),(23,'R',34,10000),(23,'R',35,10000),
    (23,'R',36,10000),(23,'R',37,10000),(23,'R',38,10000),(23,'R',39,10000),(23,'R',40,10000),(23,'R',41,10000),(23,'R',42,10000),(23,'R',43,10000),(23,'R',44,10000),(23,'R',45,10000),(23,'R',46,10000),(23,'R',47,10000),
    (23,'R',53,8000),(23,'R',54,8000),(23,'R',55,8000),(23,'R',56,8000),(23,'R',57,8000),(23,'R',58,8000),(23,'R',59,8000),(23,'R',60,12000),(23,'R',61,12000),(23,'R',62,12000),(23,'R',63,12000),(25,'R',43,15800),
    (25,'R',44,15800),(25,'R',45,200000),(25,'R',46,15800),(25,'R',47,15800),(25,'R',48,15800),(25,'R',49,15800),(25,'R',50,15800),(25,'R',51,15800),(25,'R',52,15800),(25,'R',53,15800),(25,'R',54,15800),(25,'R',55,15800),
    (25,'R',56,15800),(25,'R',57,15800),(25,'R',58,15800),(25,'R',59,15800),(25,'R',60,15800),(25,'R',61,15800),(25,'R',62,15600),(26,'R',26,4000),(26,'R',27,4000),(26,'R',28,4000),(26,'R',29,4000),(26,'R',30,8000),
    (26,'R',32,8000),(26,'R',34,8000),(26,'R',36,4000),(26,'R',37,4000),(26,'R',38,4000),(26,'R',39,4000),(26,'R',40,4000),(26,'R',41,4000),(26,'R',42,4000),(26,'R',43,2000),(28,'R',6,6000),(28,'R',8,6000),
    (28,'R',9,6000),(28,'R',11,6000),(28,'R',13,6000),(28,'R',16,6000),(28,'R',18,18000),(28,'R',21,6000),(28,'R',24,6000),(28,'R',26,12000),(28,'R',28,12000),(28,'R',30,6000),(28,'R',31,6000),(28,'R',33,6000),
    (28,'R',35,6000),(28,'R',36,6000),(33,'R',24,25000),(33,'R',25,25000),(33,'R',26,25000),(33,'R',27,25000),(33,'R',28,25000),(33,'R',29,25000),(33,'R',30,25000),(33,'R',31,25000),(33,'R',32,25000),(33,'R',33,25000),
    (33,'R',34,25000),(33,'R',35,25000),(33,'R',36,25000),(33,'R',37,25000),(33,'R',38,20000),(33,'R',39,30000),(33,'R',40,25000),(33,'R',41,25000),(33,'R',42,25000),(33,'R',43,25000),(34,'R',23,10000),(34,'R',24,10000),
    (34,'R',25,10000),(34,'R',26,10000),(34,'R',27,10000),(34,'R',28,10000),(34,'R',29,10000),(34,'R',30,10000),(34,'R',31,10000),(34,'R',32,10000),(34,'R',33,10000),(34,'R',34,10000),(34,'R',35,10000),(34,'R',36,10000),
    (34,'R',37,10000),(34,'R',38,10000),(34,'R',39,10000),(34,'R',40,10000),(34,'R',41,10000),(34,'R',42,10000),(34,'R',43,10000),(34,'R',44,10000),(34,'R',45,10000),(34,'R',46,10000),(34,'R',47,10000),(34,'R',48,10000),
    (35,'R',27,10000),(35,'R',28,10000),(35,'R',29,10000),(35,'R',30,10000),(35,'R',31,10000),(35,'R',32,10000),(35,'R',33,10000),(35,'R',34,10000),(35,'R',35,10000),(35,'R',36,10000),(35,'R',37,10000),(35,'R',38,10000),
    (35,'R',39,10000),(35,'R',40,10000),(35,'R',41,10000),(35,'R',42,10000),(35,'R',43,10000),(35,'R',44,10000),(35,'R',45,10000),(35,'R',46,10000),(35,'R',47,10000),(35,'R',48,10000),(35,'R',49,10000),(35,'R',50,10000),
    (35,'R',51,10000),(35,'R',52,10000),(35,'R',53,10000),(35,'R',54,10000),(35,'R',56,20000),(35,'R',57,10000),(35,'R',58,10000),(35,'R',59,10000),(35,'R',60,10000),(35,'R',61,10000),(35,'R',62,10000),(35,'R',63,10000),
    (37,'R',37,5000),(37,'R',38,5000),(37,'R',39,5000),(37,'R',40,5000),(37,'R',41,5000),(37,'R',42,5000),(37,'R',43,5000),(37,'R',44,10000),(37,'R',45,10000),(37,'R',46,10000),(37,'R',47,10000),(37,'R',48,10000),
    (37,'R',49,10000),(37,'R',50,10000),(37,'R',51,10000),(37,'R',52,10000),(37,'R',53,10000),(37,'R',54,10000),(37,'R',55,10000),(37,'R',56,30000),(37,'R',58,20000),(37,'R',61,100800),(38,'R',38,10000),(38,'R',39,10000),
    (38,'R',40,10000),(38,'R',41,10000),(38,'R',42,10000),(38,'R',43,10000),(38,'R',44,10000),(38,'R',45,10000),(38,'R',46,10000),(38,'R',47,10000),(38,'R',48,10000),(38,'R',49,10000),(38,'R',50,10000),(38,'R',51,10000),
    (38,'R',52,10000),(38,'R',53,10000),(38,'R',54,10000),(38,'R',55,10000),(38,'R',56,10000),(38,'R',57,10000),(38,'R',58,10000),(38,'R',59,10000),(38,'R',60,10000),(38,'R',61,10000),(38,'R',62,10000),(38,'R',63,10000),
    (39,'R',41,75000),(39,'R',42,75000),(39,'R',43,75000),(39,'R',44,75000),(39,'R',45,75000),(39,'R',46,150000),(39,'R',47,150000),(39,'R',48,75000),(39,'R',50,75000),(39,'R',51,75000),(39,'R',52,150000),(39,'R',54,75000),
    (39,'R',55,75000),(39,'R',56,75000),(39,'R',57,75000),(39,'R',58,75000),(39,'R',59,75000),(40,'R',47,7000),(40,'R',48,7000),(40,'R',49,160000),(41,'R',53,10000),(41,'R',54,10000),(41,'R',55,10000),(41,'R',56,10000),
    (41,'R',57,10000),(41,'R',58,10000),(41,'R',59,10000),(41,'R',60,10000),(41,'R',61,10000),(41,'R',62,10000),(41,'R',63,10000),(42,'R',58,10000),(42,'R',59,10000);

UPDATE b SET MemberID = m.memberId FROM #b b JOIN dbo.tb_member_mst m ON m.MemberShipNo = b.MemberShipNo;
UPDATE b SET ChildID = c.memberChildId FROM #b b JOIN dbo.tb_member_child_det c ON c.memberId = b.MemberID AND c.ChildName = b.ChildName;

DECLARE @company int = ISNULL((SELECT MIN(CompanyID) FROM dbo.tb_member_mst WHERE CompanyID IS NOT NULL), 1);

DELETE FROM dbo.tb_member_loan_payment;
DELETE FROM dbo.tb_member_loan_det;

INSERT INTO dbo.tb_member_loan_det
    (CompanyID, TransDate, MemberID, memberChildID, LoanCategory, LoanSerialNo, BorrowerName, BorrowerFatherName, BorrowerContact,
     ApprovedOn, LoanFor, RequestAmount, ApprovedAmount, CurrentStatus,
     Guarantor1Name, Guarantor1Contact, Guarantor1Amount, Guarantor2Name, Guarantor2Contact, Guarantor2Amount,
     BondPaper, AdvanceCheques, PreviousLoanAmount, Remarks, Locked)
SELECT @company, f.FirstDate, b.MemberID, ISNULL(b.ChildID, 0), b.Category, b.Serial, b.Name, b.Father, b.Contact,
       f.FirstDate,
       -- what the loan is for: Higher Education for H.E.; otherwise the nature of the member's latest other loan, else MISC
       CASE WHEN b.Category = 'H.E.' THEN '16'
            ELSE ISNULL((SELECT TOP 1 o.LoanFor FROM dbo.tb_member_loan_det_bak_20261028 o
                         WHERE o.MemberID = b.MemberID AND o.LoanFor NOT IN ('16', '37', '42') ORDER BY o.LoanApprovalID DESC), '20') END,
       ISNULL(f.Issued, 0), ISNULL(f.Issued, 0), b.Status,
       b.G1, b.G1Contact, b.G1Amt, b.G2, b.G2Contact, b.G2Amt,
       b.Bond, b.AdvChq, b.PrevAmt, NULL, 1
FROM #b b
LEFT JOIN (SELECT Serial, Issued = SUM(CASE WHEN Kind = 'I' THEN Amount END),
                  FirstDate = MIN(CASE WHEN MonthIdx < 0 THEN CONVERT(datetime, '2021-06-30', 120) ELSE DATEADD(MONTH, MonthIdx, CONVERT(datetime, '2021-07-01', 120)) END)
           FROM #t GROUP BY Serial) f ON f.Serial = b.Serial;

INSERT INTO dbo.tb_member_loan_payment (MemberID, LoanApprovalID, TransDate, Post, Debit, Credit, ChequeDate, Remarks)
SELECT d.MemberID, d.LoanApprovalID,
       CASE WHEN t.MonthIdx < 0 THEN CONVERT(datetime, '2021-06-30', 120) ELSE DATEADD(MONTH, t.MonthIdx, CONVERT(datetime, '2021-07-01', 120)) END,
       1,
       CASE WHEN t.Kind = 'R' THEN t.Amount ELSE 0 END,
       CASE WHEN t.Kind = 'I' THEN t.Amount ELSE 0 END,
       NULL,
       CASE WHEN t.MonthIdx < 0 THEN 'Loan.xlsx opening balance (Jul-2021)' WHEN t.Kind = 'I' THEN 'Loan.xlsx loan issued' ELSE 'Loan.xlsx installment received' END
FROM #t t
JOIN dbo.tb_member_loan_det d ON d.LoanSerialNo = t.Serial
ORDER BY t.Serial, t.MonthIdx, t.Kind;

COMMIT;

-- check: totals (expected paid 12,247,209  received 9,597,541  balance 2,649,668) and borrowers not linked to a member
SELECT Loans = COUNT(DISTINCT d.LoanApprovalID), Paid = SUM(ISNULL(p.Credit, 0)), Received = SUM(ISNULL(p.Debit, 0)),
       Balance = SUM(ISNULL(p.Credit, 0) - ISNULL(p.Debit, 0))
FROM dbo.tb_member_loan_det d LEFT JOIN dbo.tb_member_loan_payment p ON p.LoanApprovalID = d.LoanApprovalID;

SELECT Serial, Name, Category, MemberShipNo, ChildName,
       Linked = CASE WHEN MemberShipNo IS NULL THEN 'not a member (name only)'
                     WHEN MemberID IS NULL THEN 'MEMBERSHIP NO NOT FOUND - link it on the Loan Register page'
                     WHEN ChildName IS NOT NULL AND ChildID IS NULL THEN 'CHILD NOT FOUND - member linked only'
                     ELSE 'ok' END
FROM #b
WHERE MemberID IS NULL OR (ChildName IS NOT NULL AND ChildID IS NULL)
ORDER BY Serial;

DROP TABLE #b;
DROP TABLE #t;
GO

SET NOEXEC OFF;
GO

/* ################################################################
   PART: 27 Database Maintenance   (source file: db_maintenance.sql)
   ################################################################ */
/* ==========================================================================
   Database Maintenance page (Configuration -> Database Maintenance, Admin/DbMaintenance.aspx)
   Ported from AH Denim (its Master_Sp_* procedures). Run once on the website database (KSVJClone). Safe to run again.
   Changes no business data.

     DbMaint_RunLog                  every run of the page (preview or real) - who, when, how long, OK / FAILED, messages
     TableSizeHistory                table sizes per day (filled by "Log table sizes now" and by the full maintenance)
     sp_DbMaint_HealthCheck          read-only: missing indexes, fragmentation, stale statistics, biggest tables, top waits
     sp_DbMaint_UpdateStaleStatistics @DryRun 1 = list only, 0 = UPDATE STATISTICS on the stale tables (light)
     sp_DbMaint_RebuildIndexes       @DryRun 1 = list only, 0 = REORGANIZE 10-30% / REBUILD > 30% fragmented indexes
                                     (a rebuild locks its table while it runs - the page asks for a typed confirmation)
     sp_DbMaint_LogTableSizes        today's table sizes into TableSizeHistory
     sp_DbMaint_RunAll               statistics + indexes + sizes in one call (also for Windows Task Scheduler / SQL Agent:
                                         sqlcmd -S <server> -d KSVJClone -E -Q "EXEC sp_DbMaint_RunAll @DryRun = 0"  weekly, Sunday night)
     sp_DbMaint_DiskReport           read-only: database files, drive free space, fragmentation summary, worst 20 indexes
     sp_DbMaint_BusySessions         number of other sessions running a query / holding a transaction (a rebuild waits for 0)
     sp_DbMaint_RunLog_Add / _List   the run log
   Menu entry: "Database Maintenance" (Configuration), same roles as Fiscal Year (admin only).

   Permissions: the health check / disk report read server views; when the website login lacks VIEW SERVER STATE those
   sections show a message instead of failing. Updating statistics and rebuilding indexes need ALTER on the tables
   (db_owner / db_ddladmin).
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID('dbo.DbMaint_RunLog', 'U') IS NULL
    CREATE TABLE dbo.DbMaint_RunLog (
        RunId       int IDENTITY(1,1) CONSTRAINT PK_DbMaint_RunLog PRIMARY KEY,
        ActionName  varchar(30)   NOT NULL,
        IsDryRun    bit           NOT NULL,
        RunBy       nvarchar(100) NULL,
        StartedOn   datetime      NOT NULL CONSTRAINT DF_DbMaint_RunLog_Started DEFAULT (GETDATE()),
        DurationSec int           NULL,
        Status      varchar(20)   NULL,      -- OK / FAILED
        Messages    nvarchar(max) NULL
    );
GO

IF OBJECT_ID('dbo.TableSizeHistory', 'U') IS NULL
    CREATE TABLE dbo.TableSizeHistory (
        SnapshotDate date          NOT NULL,
        TableName    sysname       NOT NULL,
        RowCounts    bigint        NULL,
        TotalSpaceMB decimal(12,2) NULL,
        UsedSpaceMB  decimal(12,2) NULL,
        CONSTRAINT PK_TableSizeHistory PRIMARY KEY (SnapshotDate, TableName)
    );
GO

/* ---- health check (read-only) ---- */
IF OBJECT_ID('dbo.sp_DbMaint_HealthCheck', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_DbMaint_HealthCheck AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_DbMaint_HealthCheck
AS
BEGIN
    SET NOCOUNT ON;

    -- 1. missing indexes SQL Server has noticed since its last restart (higher impact = bigger win)
    BEGIN TRY
        SELECT TOP 20
            OBJECT_NAME(mid.object_id) AS TableName,
            CAST(migs.avg_total_user_cost * migs.avg_user_impact * (migs.user_seeks + migs.user_scans) AS decimal(18,2)) AS EstimatedImpact,
            migs.user_seeks AS UserSeeks, migs.user_scans AS UserScans,
            mid.equality_columns AS EqualityColumns, mid.inequality_columns AS InequalityColumns, mid.included_columns AS IncludedColumns
        FROM sys.dm_db_missing_index_group_stats migs
        JOIN sys.dm_db_missing_index_groups mig ON migs.group_handle = mig.index_group_handle
        JOIN sys.dm_db_missing_index_details mid ON mig.index_handle = mid.index_handle
        WHERE mid.database_id = DB_ID()
        ORDER BY EstimatedImpact DESC;
    END TRY
    BEGIN CATCH
        PRINT 'Missing indexes not available: ' + ERROR_MESSAGE();
    END CATCH

    -- 2. fragmented indexes: > 30% = REBUILD, 10-30% = REORGANIZE (tiny indexes ignored)
    BEGIN TRY
        SELECT OBJECT_NAME(ips.object_id) AS TableName, i.name AS IndexName,
               CAST(ips.avg_fragmentation_in_percent AS decimal(5,1)) AS FragmentationPercent, ips.page_count AS Pages
        FROM sys.dm_db_index_physical_stats(DB_ID(), NULL, NULL, NULL, 'LIMITED') ips
        JOIN sys.indexes i ON ips.object_id = i.object_id AND ips.index_id = i.index_id
        WHERE ips.page_count > 100 AND ips.avg_fragmentation_in_percent > 10
        ORDER BY ips.avg_fragmentation_in_percent DESC;
    END TRY
    BEGIN CATCH
        PRINT 'Fragmentation not available: ' + ERROR_MESSAGE();
    END CATCH

    -- 3. statistics with changed rows since their last update
    BEGIN TRY
        SELECT OBJECT_NAME(s.object_id) AS TableName, s.name AS StatName,
               STATS_DATE(s.object_id, s.stats_id) AS LastUpdated,
               sp.rows AS RowCounts, sp.rows_sampled AS RowsSampled, sp.modification_counter AS ChangedRows
        FROM sys.stats s
        CROSS APPLY sys.dm_db_stats_properties(s.object_id, s.stats_id) sp
        WHERE OBJECTPROPERTY(s.object_id, 'IsUserTable') = 1
          AND sp.modification_counter > 0
        ORDER BY sp.modification_counter DESC;
    END TRY
    BEGIN CATCH
        PRINT 'Statistics not available: ' + ERROR_MESSAGE();
    END CATCH

    -- 4. biggest tables (rows summed over partitions)
    SELECT TOP 20
        t.name AS TableName,
        SUM(p.rows) AS RowCounts,
        CAST(SUM(a.total_pages) * 8.0 / 1024 AS decimal(12,2)) AS TotalSpaceMB,
        CAST(SUM(a.used_pages) * 8.0 / 1024 AS decimal(12,2)) AS UsedSpaceMB
    FROM sys.tables t
    JOIN sys.indexes i ON t.object_id = i.object_id
    JOIN sys.partitions p ON i.object_id = p.object_id AND i.index_id = p.index_id
    JOIN sys.allocation_units a ON p.partition_id = a.container_id
    WHERE t.is_ms_shipped = 0 AND i.index_id IN (0, 1)
    GROUP BY t.name
    ORDER BY TotalSpaceMB DESC;

    -- 5. what SQL Server waits on most since its last restart (needs VIEW SERVER STATE)
    BEGIN TRY
        SELECT TOP 15 wait_type AS WaitType, CAST(wait_time_ms / 1000.0 AS decimal(18,1)) AS WaitTimeSeconds, waiting_tasks_count AS WaitingTasks
        FROM sys.dm_os_wait_stats
        WHERE wait_type NOT LIKE '%SLEEP%' AND wait_type NOT LIKE 'BROKER%'
          AND wait_type NOT IN ('CLR_SEMAPHORE', 'LAZYWRITER_SLEEP', 'RESOURCE_QUEUE', 'SQLTRACE_BUFFER_FLUSH',
                                'WAITFOR', 'LOGMGR_QUEUE', 'CHECKPOINT_QUEUE', 'REQUEST_FOR_DEADLOCK_SEARCH',
                                'XE_TIMER_EVENT', 'BROKER_TO_FLUSH', 'BROKER_TASK_STOP', 'CLR_MANUAL_EVENT',
                                'CLR_AUTO_EVENT', 'DISPATCHER_QUEUE_SEMAPHORE', 'FT_IFTS_SCHEDULER_IDLE_WAIT',
                                'XE_DISPATCHER_WAIT', 'XE_DISPATCHER_JOIN')
        ORDER BY wait_time_ms DESC;
    END TRY
    BEGIN CATCH
        PRINT 'Wait statistics not available (the database login lacks VIEW SERVER STATE).';
    END CATCH
END
GO

/* ---- stale statistics ---- */
IF OBJECT_ID('dbo.sp_DbMaint_UpdateStaleStatistics', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_DbMaint_UpdateStaleStatistics AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_DbMaint_UpdateStaleStatistics
    @MinModificationRatio float = 0.20,   -- stale when changed rows >= 20% of the rows
    @MinRowCount int = 500,               -- small tables are ignored
    @DryRun bit = 1                       -- 1 = list only, 0 = update them
AS
BEGIN
    SET NOCOUNT ON;

    IF OBJECT_ID('tempdb..#Stale') IS NOT NULL DROP TABLE #Stale;

    SELECT OBJECT_SCHEMA_NAME(s.object_id) AS SchemaName, OBJECT_NAME(s.object_id) AS TableName, s.name AS StatName,
           STATS_DATE(s.object_id, s.stats_id) AS LastUpdated, sp.rows AS RowCounts, sp.modification_counter AS ChangedRows,
           CAST(CAST(sp.modification_counter AS float) / NULLIF(sp.rows, 0) AS decimal(12,2)) AS ChangedRatio
    INTO #Stale
    FROM sys.stats s
    CROSS APPLY sys.dm_db_stats_properties(s.object_id, s.stats_id) sp
    JOIN sys.tables t ON s.object_id = t.object_id
    WHERE t.is_ms_shipped = 0
      AND sp.rows >= @MinRowCount
      AND sp.modification_counter >= sp.rows * @MinModificationRatio;

    -- one UPDATE STATISTICS per table (updates every statistic of that table)
    DECLARE @sql nvarchar(max);
    SET @sql = N'';
    SELECT @sql = @sql + N'UPDATE STATISTICS ' + QUOTENAME(SchemaName) + N'.' + QUOTENAME(TableName) + N';' + CHAR(13) + CHAR(10)
    FROM (SELECT DISTINCT SchemaName, TableName FROM #Stale) x;

    SELECT TableName, StatName, LastUpdated, RowCounts, ChangedRows, ChangedRatio FROM #Stale ORDER BY ChangedRatio DESC;

    IF @DryRun = 1
    BEGIN
        PRINT '--- PREVIEW: nothing executed. Statements that would run: ---';
        PRINT @sql;
    END
    ELSE IF @sql <> N''
    BEGIN
        PRINT '--- Updating statistics ---';
        EXEC sys.sp_executesql @sql;
        PRINT 'Done.';
    END

    DROP TABLE #Stale;
END
GO

/* ---- fragmented indexes ---- */
IF OBJECT_ID('dbo.sp_DbMaint_RebuildIndexes', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_DbMaint_RebuildIndexes AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_DbMaint_RebuildIndexes
    @MinPageCount int = 100,              -- small indexes are ignored
    @ReorganizeThreshold float = 10.0,    -- 10-30% -> REORGANIZE (online, light)
    @RebuildThreshold float = 30.0,       -- > 30% -> REBUILD (locks the table while it runs)
    @DryRun bit = 1                       -- 1 = list only, 0 = run
AS
BEGIN
    SET NOCOUNT ON;

    IF OBJECT_ID('tempdb..#Actions') IS NOT NULL DROP TABLE #Actions;

    SELECT OBJECT_SCHEMA_NAME(ips.object_id) AS SchemaName, OBJECT_NAME(ips.object_id) AS TableName, i.name AS IndexName,
           CAST(ips.avg_fragmentation_in_percent AS decimal(5,1)) AS FragmentationPercent, ips.page_count AS Pages,
           CASE WHEN ips.avg_fragmentation_in_percent > @RebuildThreshold THEN 'REBUILD' ELSE 'REORGANIZE' END AS Action
    INTO #Actions
    FROM sys.dm_db_index_physical_stats(DB_ID(), NULL, NULL, NULL, 'LIMITED') ips
    JOIN sys.indexes i ON ips.object_id = i.object_id AND ips.index_id = i.index_id
    JOIN sys.tables t ON t.object_id = ips.object_id
    WHERE t.is_ms_shipped = 0
      AND ips.page_count > @MinPageCount
      AND ips.avg_fragmentation_in_percent > @ReorganizeThreshold
      AND i.name IS NOT NULL          -- heaps have no index to rebuild
      AND i.is_disabled = 0
      AND ips.alloc_unit_type_desc = 'IN_ROW_DATA';

    DECLARE @n int;
    SELECT @n = COUNT(*) FROM #Actions;
    PRINT CAST(@n AS varchar(10)) + ' index(es) need attention.';

    SELECT TableName, IndexName, FragmentationPercent, Pages, Action FROM #Actions ORDER BY FragmentationPercent DESC;

    DECLARE @sql nvarchar(max);
    SET @sql = N'';
    SELECT @sql = @sql + N'ALTER INDEX ' + QUOTENAME(IndexName) + N' ON ' + QUOTENAME(SchemaName) + N'.' + QUOTENAME(TableName)
                + N' ' + Action + N';' + CHAR(13) + CHAR(10)
    FROM #Actions;

    IF @DryRun = 1
    BEGIN
        PRINT '--- PREVIEW: nothing executed. Statements that would run: ---';
        PRINT @sql;
    END
    ELSE IF @sql <> N''
    BEGIN
        PRINT '--- Reorganizing / rebuilding indexes ---';
        EXEC sys.sp_executesql @sql;
        PRINT 'Done.';
    END

    DROP TABLE #Actions;
END
GO

/* ---- table sizes of today ---- */
IF OBJECT_ID('dbo.sp_DbMaint_LogTableSizes', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_DbMaint_LogTableSizes AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_DbMaint_LogTableSizes
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM dbo.TableSizeHistory WHERE SnapshotDate = CAST(GETDATE() AS date);

    INSERT INTO dbo.TableSizeHistory (SnapshotDate, TableName, RowCounts, TotalSpaceMB, UsedSpaceMB)
    SELECT CAST(GETDATE() AS date), t.name, SUM(p.rows),
           CAST(SUM(a.total_pages) * 8.0 / 1024 AS decimal(12,2)),
           CAST(SUM(a.used_pages) * 8.0 / 1024 AS decimal(12,2))
    FROM sys.tables t
    JOIN sys.indexes i ON t.object_id = i.object_id
    JOIN sys.partitions p ON i.object_id = p.object_id AND i.index_id = p.index_id
    JOIN sys.allocation_units a ON p.partition_id = a.container_id
    WHERE t.is_ms_shipped = 0 AND i.index_id IN (0, 1)
    GROUP BY t.name;

    PRINT CAST(@@ROWCOUNT AS varchar(10)) + ' table sizes logged.';
END
GO

/* ---- everything in one call ---- */
IF OBJECT_ID('dbo.sp_DbMaint_RunAll', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_DbMaint_RunAll AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_DbMaint_RunAll
    @DryRun bit = 1
AS
BEGIN
    SET NOCOUNT ON;

    PRINT '=== Maintenance started: ' + CONVERT(varchar(30), GETDATE(), 120) + ' ===';

    PRINT '--- Step 1: stale statistics ---';
    EXEC dbo.sp_DbMaint_UpdateStaleStatistics @DryRun = @DryRun;

    PRINT '--- Step 2: fragmented indexes ---';
    EXEC dbo.sp_DbMaint_RebuildIndexes @DryRun = @DryRun;

    PRINT '--- Step 3: table sizes ---';
    IF @DryRun = 0
        EXEC dbo.sp_DbMaint_LogTableSizes;
    ELSE
        PRINT '(skipped in preview)';

    PRINT '=== Maintenance finished: ' + CONVERT(varchar(30), GETDATE(), 120) + ' ===';
END
GO

/* ---- disk and fragmentation reports (read-only) ---- */
IF OBJECT_ID('dbo.sp_DbMaint_DiskReport', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_DbMaint_DiskReport AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_DbMaint_DiskReport
    @Part int = 1        -- 1 database files, 2 drive free space, 3 fragmentation summary, 4 worst 20 indexes
AS
BEGIN
    SET NOCOUNT ON;

    IF @Part = 1
        SELECT name AS FileName, type_desc AS FileType, physical_name AS PhysicalPath,
               CAST(size * 8.0 / 1024 AS decimal(12,1)) AS SizeMB,
               CAST(FILEPROPERTY(name, 'SpaceUsed') * 8.0 / 1024 AS decimal(12,1)) AS UsedMB,
               CAST((size - FILEPROPERTY(name, 'SpaceUsed')) * 8.0 / 1024 AS decimal(12,1)) AS FreeInsideFileMB,
               CASE WHEN is_percent_growth = 1 THEN CAST(growth AS varchar(10)) + ' %' ELSE CAST(growth * 8 / 1024 AS varchar(10)) + ' MB' END AS AutoGrowth,
               CASE WHEN max_size = -1 THEN 'Unlimited' ELSE CAST(CAST(max_size * 8.0 / 1024 AS decimal(12,0)) AS varchar(20)) + ' MB' END AS MaxSize
        FROM sys.database_files
        ORDER BY type, file_id;
    ELSE IF @Part = 2
        -- needs VIEW SERVER STATE; the page shows a message when it is refused
        SELECT DISTINCT vs.volume_mount_point AS Drive,
               CAST(vs.total_bytes / 1073741824.0 AS decimal(12,1)) AS TotalGB,
               CAST(vs.available_bytes / 1073741824.0 AS decimal(12,1)) AS FreeGB,
               CAST(vs.available_bytes * 100.0 / vs.total_bytes AS decimal(5,1)) AS FreePercent
        FROM sys.master_files mf
        CROSS APPLY sys.dm_os_volume_stats(mf.database_id, mf.file_id) vs
        WHERE mf.database_id = DB_ID();
    ELSE IF @Part = 3
        SELECT x.FragmentationBand, COUNT(*) AS Indexes, SUM(x.page_count) AS TotalPages
        FROM (SELECT ips.page_count,
                     CASE WHEN ips.avg_fragmentation_in_percent > 30 THEN '3. Over 30% (needs REBUILD)'
                          WHEN ips.avg_fragmentation_in_percent > 10 THEN '2. 10-30% (needs REORGANIZE)'
                          ELSE '1. Under 10% (healthy)' END AS FragmentationBand
              FROM sys.dm_db_index_physical_stats(DB_ID(), NULL, NULL, NULL, 'LIMITED') ips
              WHERE ips.page_count > 100 AND ips.index_id > 0) x
        GROUP BY x.FragmentationBand
        ORDER BY x.FragmentationBand;
    ELSE IF @Part = 4
        SELECT TOP 20 OBJECT_NAME(ips.object_id) AS TableName, i.name AS IndexName,
               CAST(ips.avg_fragmentation_in_percent AS decimal(5,1)) AS FragmentationPercent, ips.page_count AS Pages,
               CAST(ips.page_count * 8.0 / 1024 AS decimal(12,1)) AS SizeMB
        FROM sys.dm_db_index_physical_stats(DB_ID(), NULL, NULL, NULL, 'LIMITED') ips
        JOIN sys.indexes i ON i.object_id = ips.object_id AND i.index_id = ips.index_id
        WHERE ips.page_count > 100 AND ips.avg_fragmentation_in_percent > 10 AND i.name IS NOT NULL
        ORDER BY ips.avg_fragmentation_in_percent DESC;
    ELSE
        RAISERROR('Unknown report part.', 16, 1);
END
GO

/* ---- other sessions busy on this database right now (a rebuild is refused while > 0) ---- */
IF OBJECT_ID('dbo.sp_DbMaint_BusySessions', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_DbMaint_BusySessions AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_DbMaint_BusySessions
AS
BEGIN
    SET NOCOUNT ON;

    -- without VIEW SERVER STATE only the own session is visible: the count is then 0 and the check is skipped
    SELECT COUNT(*) AS BusySessions
    FROM sys.dm_exec_sessions s
    WHERE s.is_user_process = 1 AND s.session_id <> @@SPID AND s.database_id = DB_ID()
      AND (s.open_transaction_count > 0 OR EXISTS (SELECT 1 FROM sys.dm_exec_requests q WHERE q.session_id = s.session_id));
END
GO

/* ---- run log ---- */
IF OBJECT_ID('dbo.sp_DbMaint_RunLog_Add', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_DbMaint_RunLog_Add AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_DbMaint_RunLog_Add
    @ActionName  varchar(30),
    @IsDryRun    bit,
    @RunBy       nvarchar(100) = NULL,
    @StartedOn   datetime = NULL,
    @DurationSec int = NULL,
    @Status      varchar(20) = NULL,
    @Messages    nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.DbMaint_RunLog (ActionName, IsDryRun, RunBy, StartedOn, DurationSec, Status, Messages)
    VALUES (@ActionName, @IsDryRun, @RunBy, ISNULL(@StartedOn, GETDATE()), @DurationSec, @Status, @Messages);
END
GO

IF OBJECT_ID('dbo.sp_DbMaint_RunLog_List', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_DbMaint_RunLog_List AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_DbMaint_RunLog_List
    @Top int = 30
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (@Top) StartedOn, ActionName, CASE IsDryRun WHEN 1 THEN 'Preview' ELSE 'RUN' END AS Mode,
           RunBy, DurationSec, Status
    FROM dbo.DbMaint_RunLog
    ORDER BY RunId DESC;
END
GO

/* ---- menu entry: Configuration -> Database Maintenance, roles of Fiscal Year (admin) ---- */
DECLARE @f varchar(100), @n varchar(100), @c varchar(100), @g varchar(100);
DECLARE @cols nvarchar(max), @sel nvarchar(max), @sql nvarchar(max);
SELECT @f = 'DbMaintenance.aspx', @n = 'Database Maintenance', @c = 'FiscalYear.aspx', @g = 'Admin';

SELECT @cols = STUFF((SELECT ', ' + QUOTENAME(c.name) FROM sys.columns c
                      WHERE c.object_id = OBJECT_ID('dbo.User_RoleAccessDetail') AND c.is_identity = 0 AND c.is_computed = 0
                        AND c.name <> 'RoleAccessMasterId' ORDER BY c.column_id FOR XML PATH('')), 1, 2, ''),
       @sel  = STUFF((SELECT ', d.' + QUOTENAME(c.name) FROM sys.columns c
                      WHERE c.object_id = OBJECT_ID('dbo.User_RoleAccessDetail') AND c.is_identity = 0 AND c.is_computed = 0
                        AND c.name <> 'RoleAccessMasterId' ORDER BY c.column_id FOR XML PATH('')), 1, 2, '');

IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = @c)
    RAISERROR('%s not found in User_RoleAccessMaster - menu entry %s NOT added.', 16, 1, @c, @f);
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT @n, @f, '', '', '', @g, 28, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = @c
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = @f AND x.CompanyID = s.CompanyID);

    SET @sql = N'
    INSERT INTO dbo.User_RoleAccessDetail (RoleAccessMasterId, ' + @cols + N')
    SELECT n.RoleAccessMasterId, ' + @sel + N'
    FROM dbo.User_RoleAccessMaster n
    JOIN dbo.User_RoleAccessMaster s ON s.ForMenu = @c AND s.CompanyID = n.CompanyID
    JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = s.RoleAccessMasterId
    WHERE n.ForMenu = @f
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql, N'@c varchar(100), @f varchar(100)', @c = @c, @f = @f;
END
GO

-- check
SELECT m.ForMenu, m.MenuName, m.GroupName, m.CompanyID, COUNT(d.RoleId) AS Roles
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu IN ('FiscalYear.aspx', 'DbMaintenance.aspx')
GROUP BY m.ForMenu, m.MenuName, m.GroupName, m.CompanyID;
GO

SET NOEXEC OFF;
GO


/* ################################################################
   PART: 28 Double Posted Vouchers   (source file: voucher_double_post.sql)
   ################################################################ */
/* ==========================================================================
   Double Posted Vouchers Check (Accounts -> Double Posted Vouchers, Admin/VoucherDoublePostCheck.aspx)
   Run once on the website database (KSVJClone). Safe to run again.

   KSVJ has no purchase invoices (the AH Denim page checked those); here the check is on the vouchers (PV, RV, JV).
   A voucher is DOUBLE POSTED when its ledger (Account_Transaction) holds the same line more than once: same voucher,
   same voucher line (VoucherDetailId), same account, same debit and credit. That happens when Post / Save & Lock is
   clicked twice (e.g. RV 128199 of 05-Mar-2022: posted twice, 2 seconds apart) - the account balances then count the
   amount twice.

     sp_Voucher_DoublePost_List     vouchers of a period with repeated ledger lines (one row per voucher) and, second
                                    result, vouchers marked posted that have NO ledger lines at all (for information)
     sp_Voucher_DoublePost_Preview  the ledger lines of the chosen vouchers: Keep (first copy) / Remove (repeated copy)
     sp_Voucher_DoublePost_Fix      removes the repeated copies so each ledger line is there once (the first copy, with its
                                    member / nature tag, stays); every removed line is first saved in
                                    Account_Transaction_DoublePost_Bak (with who and when), and the voucher must still
                                    balance afterwards, otherwise nothing is changed
   Menu entry: "Double Posted Vouchers" (Accounts), same roles as Fiscal Year (admin only).
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO
SET QUOTED_IDENTIFIER ON;
GO

/* backup of every removed ledger line: same columns as Account_Transaction (created empty from it) + who / when */
IF OBJECT_ID('dbo.Account_Transaction_DoublePost_Bak', 'U') IS NULL
BEGIN
    -- (through UNION ALL so the copy has no IDENTITY column)
    SELECT * INTO dbo.Account_Transaction_DoublePost_Bak
    FROM (SELECT * FROM dbo.Account_Transaction WHERE 1 = 0 UNION ALL SELECT * FROM dbo.Account_Transaction WHERE 1 = 0) x;
    ALTER TABLE dbo.Account_Transaction_DoublePost_Bak ADD RemovedOn datetime NULL, RemovedBy varchar(50) NULL;
END
GO

/* chosen voucher ids "1,2,3" -> table (digits and commas only) */
IF OBJECT_ID('dbo.fnVoucherIdList') IS NULL
    EXEC('CREATE FUNCTION dbo.fnVoucherIdList (@Ids varchar(max)) RETURNS @t TABLE (VoucherId bigint PRIMARY KEY) AS BEGIN RETURN END');
GO
ALTER FUNCTION dbo.fnVoucherIdList (@Ids varchar(max))
RETURNS @t TABLE (VoucherId bigint PRIMARY KEY)
AS
BEGIN
    DECLARE @s varchar(max), @p int, @v varchar(30);
    SET @s = REPLACE(ISNULL(@Ids, ''), ' ', '') + ',';

    WHILE LEN(@s) > 0
    BEGIN
        SET @p = CHARINDEX(',', @s);
        SET @v = LEFT(@s, @p - 1);
        SET @s = SUBSTRING(@s, @p + 1, LEN(@s));

        IF @v <> '' AND @v NOT LIKE '%[^0-9]%' AND LEN(@v) <= 18
            AND NOT EXISTS (SELECT 1 FROM @t WHERE VoucherId = CONVERT(bigint, @v))
            INSERT INTO @t VALUES (CONVERT(bigint, @v));
    END
    RETURN;
END
GO

/* ---- list ---- */
IF OBJECT_ID('dbo.sp_Voucher_DoublePost_List', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Voucher_DoublePost_List AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Voucher_DoublePost_List
    @CompanyID   varchar(20) = NULL,
    @DateFrom    varchar(20) = NULL,       -- yyyy-MM-dd, voucher date
    @DateTo      varchar(20) = NULL,
    @VoucherType varchar(10) = NULL        -- PV / RV / JV, empty = all
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @from datetime, @to datetime;
    SET @from = CASE WHEN ISDATE(@DateFrom) = 1 THEN CONVERT(datetime, @DateFrom, 120) ELSE '19000101' END;
    SET @to   = CASE WHEN ISDATE(@DateTo) = 1 THEN DATEADD(DAY, 1, CONVERT(datetime, @DateTo, 120)) ELSE '99991231' END;
    SET @VoucherType = ISNULL(@VoucherType, '');

    -- 1. vouchers with repeated ledger lines
    SELECT m.VoucherId, m.VoucherType, m.VoucherDate, m.Narration,
           fy.YearName AS FiscalYear,
           CASE WHEN dbo.fnFiscalYearIsOpen(CONVERT(varchar(50), m.CompanyId), m.FiscalYearId) = 1 THEN 'Open' ELSE 'Closed' END AS FiscalYearStatus,
           l.LedgerLines, l.RepeatedLines, l.RepeatedDebit,
           (SELECT SUM(ISNULL(d.Debit, 0) + ISNULL(d.Credit, 0)) FROM dbo.Account_VoucherEDetail d WHERE d.VoucherId = m.VoucherId) AS VoucherAmount,
           l.FirstPostedOn, l.LastPostedOn
    FROM dbo.Account_VoucherEMaster m
    JOIN (SELECT x.VoucherId,
                 COUNT(*) AS LedgerLines,
                 SUM(CASE WHEN x.Copy > 1 THEN 1 ELSE 0 END) AS RepeatedLines,
                 SUM(CASE WHEN x.Copy > 1 THEN ISNULL(x.Debit, 0) ELSE 0 END) AS RepeatedDebit,
                 MIN(x.LastUpdateDate) AS FirstPostedOn, MAX(x.LastUpdateDate) AS LastPostedOn
          FROM (SELECT t.VoucherId, t.Debit, t.LastUpdateDate,
                       ROW_NUMBER() OVER (PARTITION BY t.VoucherId, t.VoucherDetailId, t.AccountIDNew, t.Debit, t.Credit
                                          ORDER BY t.AccountTransactionId) AS Copy
                FROM dbo.Account_Transaction t
                WHERE t.VoucherId IS NOT NULL
                  AND (CONVERT(varchar(20), t.CompanyId) = @CompanyID OR ISNULL(@CompanyID, '') IN ('', '0'))) x
          GROUP BY x.VoucherId
          HAVING SUM(CASE WHEN x.Copy > 1 THEN 1 ELSE 0 END) > 0) l ON l.VoucherId = m.VoucherId
    LEFT JOIN dbo.FiscalYear fy ON fy.FiscalYearId = m.FiscalYearId
    WHERE m.VoucherDate >= @from AND m.VoucherDate < @to
      AND (@VoucherType = '' OR m.VoucherType = @VoucherType)
      AND (CONVERT(varchar(20), m.CompanyId) = @CompanyID OR ISNULL(@CompanyID, '') IN ('', '0'))
    ORDER BY m.VoucherDate, m.VoucherId;

    -- 2. information: marked posted, but nothing in the ledger
    SELECT m.VoucherId, m.VoucherType, m.VoucherDate, m.Narration,
           (SELECT SUM(ISNULL(d.Debit, 0) + ISNULL(d.Credit, 0)) FROM dbo.Account_VoucherEDetail d WHERE d.VoucherId = m.VoucherId) AS VoucherAmount
    FROM dbo.Account_VoucherEMaster m
    WHERE ISNULL(m.IsPost, 0) = 1
      AND m.VoucherDate >= @from AND m.VoucherDate < @to
      AND (@VoucherType = '' OR m.VoucherType = @VoucherType)
      AND (CONVERT(varchar(20), m.CompanyId) = @CompanyID OR ISNULL(@CompanyID, '') IN ('', '0'))
      AND NOT EXISTS (SELECT 1 FROM dbo.Account_Transaction t WHERE t.VoucherId = m.VoucherId)
    ORDER BY m.VoucherDate, m.VoucherId;
END
GO

/* ---- preview of the chosen vouchers ---- */
IF OBJECT_ID('dbo.sp_Voucher_DoublePost_Preview', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Voucher_DoublePost_Preview AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Voucher_DoublePost_Preview
    @CompanyID  varchar(20) = NULL,
    @VoucherIds varchar(max) = NULL        -- "1,2,3"
AS
BEGIN
    SET NOCOUNT ON;

    SELECT x.VoucherId, x.VoucherType, x.AccountTransactionId AS LedgerId, x.VoucherDetailId AS VoucherLine,
           x.AccountIDNew AS AccountId, a.AccountTitle AS AccountName, x.Debit, x.Credit, x.PostedOn, x.PostedBy,
           CASE WHEN x.Copy > 1 THEN 'Remove (repeated copy)' ELSE 'Keep' END AS WhatHappens
    FROM (SELECT t.VoucherId, t.TransTag AS VoucherType, t.AccountTransactionId, t.VoucherDetailId, t.AccountIDNew,
                 t.Debit, t.Credit, t.LastUpdateDate AS PostedOn, t.LastUpdateUser AS PostedBy, t.CompanyId,
                 ROW_NUMBER() OVER (PARTITION BY t.VoucherId, t.VoucherDetailId, t.AccountIDNew, t.Debit, t.Credit
                                    ORDER BY t.AccountTransactionId) AS Copy
          FROM dbo.Account_Transaction t
          JOIN dbo.fnVoucherIdList(@VoucherIds) v ON v.VoucherId = t.VoucherId
          WHERE CONVERT(varchar(20), t.CompanyId) = @CompanyID OR ISNULL(@CompanyID, '') IN ('', '0')) x
    LEFT JOIN dbo.Account_Master1 a ON a.AccountID = x.AccountIDNew AND a.CompanyID = x.CompanyId
    ORDER BY x.VoucherId, x.VoucherDetailId, x.AccountTransactionId;
END
GO

/* ---- fix: keep each ledger line once ---- */
IF OBJECT_ID('dbo.sp_Voucher_DoublePost_Fix', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Voucher_DoublePost_Fix AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Voucher_DoublePost_Fix
    @CompanyID  varchar(20) = NULL,
    @VoucherIds varchar(max) = NULL,       -- "1,2,3"
    @UserId     varchar(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @r TABLE (VoucherId bigint, Result varchar(10), Message varchar(300), LinesRemoved int, AmountRemoved decimal(18,2));
    DECLARE @v bigint, @n int, @amt decimal(18,2), @diff decimal(18,2);

    DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT VoucherId FROM dbo.fnVoucherIdList(@VoucherIds);
    OPEN c;
    FETCH NEXT FROM c INTO @v;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        BEGIN TRY
            BEGIN TRAN;

            IF OBJECT_ID('tempdb..#rm') IS NOT NULL DROP TABLE #rm;

            SELECT x.AccountTransactionId, x.Debit
            INTO #rm
            FROM (SELECT t.AccountTransactionId, t.Debit,
                         ROW_NUMBER() OVER (PARTITION BY t.VoucherId, t.VoucherDetailId, t.AccountIDNew, t.Debit, t.Credit
                                            ORDER BY t.AccountTransactionId) AS Copy
                  FROM dbo.Account_Transaction t WITH (UPDLOCK, HOLDLOCK)
                  WHERE t.VoucherId = @v
                    AND (CONVERT(varchar(20), t.CompanyId) = @CompanyID OR ISNULL(@CompanyID, '') IN ('', '0'))) x
            WHERE x.Copy > 1;

            SELECT @n = COUNT(*), @amt = SUM(ISNULL(Debit, 0)) FROM #rm;

            IF @n = 0
            BEGIN
                COMMIT;
                INSERT INTO @r VALUES (@v, 'OK', 'Nothing repeated in the ledger of this voucher (already fixed?).', 0, 0);
            END
            ELSE
            BEGIN
                INSERT INTO dbo.Account_Transaction_DoublePost_Bak
                SELECT t.*, GETDATE(), @UserId
                FROM dbo.Account_Transaction t JOIN #rm r ON r.AccountTransactionId = t.AccountTransactionId;

                DELETE t FROM dbo.Account_Transaction t JOIN #rm r ON r.AccountTransactionId = t.AccountTransactionId;

                SELECT @diff = ROUND(SUM(ISNULL(Debit, 0)) - SUM(ISNULL(Credit, 0)), 2) FROM dbo.Account_Transaction WHERE VoucherId = @v;

                IF ISNULL(@diff, 0) <> 0
                BEGIN
                    ROLLBACK;
                    INSERT INTO @r VALUES (@v, 'ERR', 'Not changed: after removing the repeated lines the voucher would not balance (debit - credit = '
                                               + CONVERT(varchar(30), @diff) + '). Check it on the Vouchers List.', 0, 0);
                END
                ELSE
                BEGIN
                    COMMIT;
                    INSERT INTO @r VALUES (@v, 'OK', 'Repeated ledger lines removed; each line is now posted once.', @n, @amt);
                END
            END

            DROP TABLE #rm;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK;
            INSERT INTO @r VALUES (@v, 'ERR', LEFT(ERROR_MESSAGE(), 300), 0, 0);
        END CATCH

        FETCH NEXT FROM c INTO @v;
    END
    CLOSE c;
    DEALLOCATE c;

    SELECT VoucherId, Result, Message, LinesRemoved, AmountRemoved FROM @r ORDER BY VoucherId;
END
GO

/* ---- menu entry: Accounts -> Double Posted Vouchers, roles of Fiscal Year (admin) ---- */
DECLARE @f varchar(100), @n varchar(100), @c varchar(100);
DECLARE @cols nvarchar(max), @sel nvarchar(max), @sql nvarchar(max);
SELECT @f = 'VoucherDoublePostCheck.aspx', @n = 'Double Posted Vouchers', @c = 'FiscalYear.aspx';

SELECT @cols = STUFF((SELECT ', ' + QUOTENAME(c.name) FROM sys.columns c
                      WHERE c.object_id = OBJECT_ID('dbo.User_RoleAccessDetail') AND c.is_identity = 0 AND c.is_computed = 0
                        AND c.name <> 'RoleAccessMasterId' ORDER BY c.column_id FOR XML PATH('')), 1, 2, ''),
       @sel  = STUFF((SELECT ', d.' + QUOTENAME(c.name) FROM sys.columns c
                      WHERE c.object_id = OBJECT_ID('dbo.User_RoleAccessDetail') AND c.is_identity = 0 AND c.is_computed = 0
                        AND c.name <> 'RoleAccessMasterId' ORDER BY c.column_id FOR XML PATH('')), 1, 2, '');

IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = @c)
    RAISERROR('%s not found in User_RoleAccessMaster - menu entry %s NOT added.', 16, 1, @c, @f);
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT @n, @f, '', '', '', s.GroupName, ISNULL(s.Sort, 0) + 1, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = @c
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = @f AND x.CompanyID = s.CompanyID);

    SET @sql = N'
    INSERT INTO dbo.User_RoleAccessDetail (RoleAccessMasterId, ' + @cols + N')
    SELECT n.RoleAccessMasterId, ' + @sel + N'
    FROM dbo.User_RoleAccessMaster n
    JOIN dbo.User_RoleAccessMaster s ON s.ForMenu = @c AND s.CompanyID = n.CompanyID
    JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = s.RoleAccessMasterId
    WHERE n.ForMenu = @f
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql, N'@c varchar(100), @f varchar(100)', @c = @c, @f = @f;
END
GO

-- check: menu entry, and the double posted vouchers found now
SELECT m.ForMenu, m.MenuName, m.GroupName, m.CompanyID, COUNT(d.RoleId) AS Roles
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu IN ('FiscalYear.aspx', 'VoucherDoublePostCheck.aspx')
GROUP BY m.ForMenu, m.MenuName, m.GroupName, m.CompanyID;

EXEC dbo.sp_Voucher_DoublePost_List;
GO

SET NOEXEC OFF;
GO
