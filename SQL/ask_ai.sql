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
