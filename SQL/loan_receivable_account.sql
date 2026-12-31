/* ==========================================================================
   Loan -> receivable account (Chart of Account), opened automatically
   Run once on the website database (KSVJClone), after loan_register.sql. Safe to run again. BACK UP FIRST.

   When a loan is saved, the website opens an account for the borrower under the loan group of the chart and links the loan to it:
       Staff            -> 1308001 STAFF LOAN
       H.E.             -> 1308002 HIGHER EDUCATION LOAN
       Member, Wasahat  -> 1308003 MEMBERS MISC LOANS
   A second loan of the same category to the same borrower uses the same account. The groups are in dbo.tb_loan_account_head.

   Adds: tb_member_loan_det.LoanAccountID (the account) and .LoanAccountOld (1 = the loan existed before this script),
         table tb_loan_account_head, procedures sp_Loan_Account_Get / _Link / _List.
   Loans that exist today get NO account from this script: many already have one in the chart, opened by hand. Choose it on
   Loan Register -> Edit -> Receivable account.
   The account itself is created by Account_Master1_Coa_Save (the Chart of Account page). No voucher or ledger line is written.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH('dbo.tb_member_loan_det', 'LoanCategory') IS NULL OR OBJECT_ID('dbo.Account_Master1_Coa_Save', 'P') IS NULL
BEGIN
    RAISERROR('Nothing was changed: the loan columns (run loan_register.sql first) or the procedure Account_Master1_Coa_Save are missing.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---- 1 columns: only the first run marks the loans of today as old ---- */
IF COL_LENGTH('dbo.tb_member_loan_det', 'LoanAccountID') IS NULL
    ALTER TABLE dbo.tb_member_loan_det ADD LoanAccountID varchar(50) NULL;
GO
IF COL_LENGTH('dbo.tb_member_loan_det', 'LoanAccountOld') IS NULL
BEGIN
    SET XACT_ABORT ON;
    BEGIN TRAN;
    ALTER TABLE dbo.tb_member_loan_det ADD LoanAccountOld bit NULL;
    EXEC ('UPDATE dbo.tb_member_loan_det SET LoanAccountOld = 1');
    COMMIT;
END
GO

/* ---- 2 the group of each loan category ---- */
IF OBJECT_ID('dbo.tb_loan_account_head', 'U') IS NULL
CREATE TABLE dbo.tb_loan_account_head
(
     CompanyID     varchar(20) NOT NULL
    ,LoanCategory  varchar(20) NOT NULL
    ,HeadAccountID varchar(50) NOT NULL
    ,CONSTRAINT PK_tb_loan_account_head PRIMARY KEY (CompanyID, LoanCategory)
);
GO

INSERT INTO dbo.tb_loan_account_head (CompanyID, LoanCategory, HeadAccountID)
SELECT CONVERT(varchar(20), a.CompanyID), v.Category, a.AccountID
FROM (VALUES ('Staff', '1308001'), ('H.E.', '1308002'), ('Member', '1308003'), ('Wasahat', '1308003')) v(Category, Head)
JOIN dbo.Account_Master1 a ON a.AccountID = v.Head AND a.IsHeadAccount = 'Y'
WHERE NOT EXISTS (SELECT 1 FROM dbo.tb_loan_account_head h WHERE h.CompanyID = CONVERT(varchar(20), a.CompanyID) AND h.LoanCategory = v.Category);
GO

/* ---- 3 what to do for one loan ----
   Status: LINKED  the loan has its account (AccountID)
           OLD     loan from before this script, not linked yet: its account must be chosen by hand
           NOTYET  no approved amount yet: no account is opened
           FOUND   the borrower already has an account for this category (AccountID): link it
           NEW     open an account with AccountTitle under HeadAccountID
           NOHEAD / NOTFOUND
   @Force = 1: the user chose "open automatically", so an old loan or an existing link is not a reason to stop. */
IF OBJECT_ID('dbo.sp_Loan_Account_Get', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Loan_Account_Get AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Loan_Account_Get
(
     @CompanyID      varchar(20)
    ,@LoanApprovalID int
    ,@Force          bit = 0
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Found bit = 0, @Cat varchar(20), @Mid int, @Cid int, @Eid int, @BName varchar(200), @BFather varchar(200),
            @Linked varchar(50), @Old bit, @Amt numeric(18,2), @Name varchar(200), @Ref varchar(200),
            @Head varchar(50), @Title varchar(80), @Acc varchar(50), @Status varchar(20);

    SELECT @Found = 1,
           @Cat = ISNULL(NULLIF(a.LoanCategory, ''), CASE WHEN a.LoanFor IN ('16', '37', '42') THEN 'H.E.' ELSE 'Member' END),   -- same rule as sp_Loan_Register_List
           @Mid = ISNULL(a.MemberID, 0), @Cid = ISNULL(a.memberChildID, 0), @Eid = ISNULL(a.EmployeeID, 0),
           @BName = LTRIM(RTRIM(ISNULL(a.BorrowerName, ''))), @BFather = LTRIM(RTRIM(ISNULL(a.BorrowerFatherName, ''))),
           @Linked = NULLIF(a.LoanAccountID, ''), @Old = ISNULL(a.LoanAccountOld, 0), @Amt = ISNULL(a.ApprovedAmount, 0),
           @Name = LTRIM(RTRIM(COALESCE(NULLIF(LTRIM(RTRIM(a.BorrowerName)), ''), c.ChildName, emp.EmpName, m.MemberName, ''))),
           @Ref = LTRIM(RTRIM(COALESCE(NULLIF(LTRIM(RTRIM(m.MemberShipNo)), ''), NULLIF(LTRIM(RTRIM(CONVERT(varchar(50), emp.EmpCode))), ''),
                                       'S/O ' + NULLIF(LTRIM(RTRIM(a.BorrowerFatherName)), ''), '')))
    FROM dbo.tb_member_loan_det a
    LEFT JOIN dbo.tb_member_mst m ON m.memberId = a.MemberID AND ISNULL(a.MemberID, 0) <> 0
    LEFT JOIN dbo.tb_member_child_det c ON c.memberChildId = a.memberChildID AND ISNULL(a.memberChildID, 0) <> 0
    LEFT JOIN dbo.Employee_mst emp ON emp.EmpId = a.EmployeeID AND ISNULL(a.EmployeeID, 0) <> 0
    WHERE a.LoanApprovalID = @LoanApprovalID AND CONVERT(varchar(20), a.CompanyID) = @CompanyID;

    -- an account that was deleted from the chart does not count as linked
    IF @Linked IS NOT NULL AND NOT EXISTS (SELECT 1 FROM dbo.Account_Master1 WHERE CONVERT(varchar(20), CompanyID) = @CompanyID AND AccountID = @Linked)
        SET @Linked = NULL;

    SELECT @Head = h.HeadAccountID
    FROM dbo.tb_loan_account_head h
    JOIN dbo.Account_Master1 g ON g.AccountID = h.HeadAccountID AND CONVERT(varchar(20), g.CompanyID) = h.CompanyID AND g.IsHeadAccount = 'Y'
    WHERE h.CompanyID = @CompanyID AND h.LoanCategory = @Cat;

    -- the membership / employee no keeps two borrowers with the same name apart
    SET @Title = UPPER('LOAN TO ' + LEFT(@Name, 42) + CASE WHEN @Ref <> '' THEN ' (' + LEFT(@Ref, 18) + ')' ELSE '' END
                 + CASE @Cat WHEN 'H.E.' THEN ' H.E.' WHEN 'Wasahat' THEN ' WASAHAT' ELSE '' END);

    IF @Found = 0                                       SET @Status = 'NOTFOUND';
    ELSE IF @Linked IS NOT NULL AND @Force = 0          SELECT @Status = 'LINKED', @Acc = @Linked;
    ELSE IF @Old = 1 AND @Force = 0                     SET @Status = 'OLD';
    ELSE IF @Amt <= 0                                   SET @Status = 'NOTYET';
    ELSE IF @Head IS NULL                               SET @Status = 'NOHEAD';
    ELSE
    BEGIN
        -- another loan of the same borrower and category
        SELECT TOP 1 @Acc = x.LoanAccountID
        FROM dbo.tb_member_loan_det x
        JOIN dbo.Account_Master1 am ON am.AccountID = x.LoanAccountID AND CONVERT(varchar(20), am.CompanyID) = @CompanyID AND am.IsHeadAccount = 'N' AND am.IsActive = 'Y'
        WHERE x.LoanApprovalID <> @LoanApprovalID AND CONVERT(varchar(20), x.CompanyID) = @CompanyID
          AND ISNULL(x.MemberID, 0) = @Mid AND ISNULL(x.memberChildID, 0) = @Cid AND ISNULL(x.EmployeeID, 0) = @Eid
          AND LTRIM(RTRIM(ISNULL(x.BorrowerName, ''))) = @BName
          AND (@Mid <> 0 OR @Eid <> 0 OR LTRIM(RTRIM(ISNULL(x.BorrowerFatherName, ''))) = @BFather)
          AND ISNULL(NULLIF(x.LoanCategory, ''), CASE WHEN x.LoanFor IN ('16', '37', '42') THEN 'H.E.' ELSE 'Member' END) = @Cat
        ORDER BY x.LoanApprovalID DESC;

        -- or an account opened before with exactly this title (e.g. the link failed the last time)
        IF @Acc IS NULL
            SELECT TOP 1 @Acc = am.AccountID
            FROM dbo.Account_Master1 am
            WHERE CONVERT(varchar(20), am.CompanyID) = @CompanyID AND am.IsChildOf = @Head AND am.IsHeadAccount = 'N' AND am.IsActive = 'Y' AND am.AccountTitle = @Title
            ORDER BY am.AccountID;

        SET @Status = CASE WHEN @Acc IS NULL THEN 'NEW' ELSE 'FOUND' END;
    END

    SELECT Status = @Status, AccountID = ISNULL(@Acc, ''), HeadAccountID = ISNULL(@Head, ''), AccountTitle = ISNULL(@Title, ''), LoanCategory = ISNULL(@Cat, '');
END
GO

/* ---- 4 link a loan to an account of the loan groups ---- */
IF OBJECT_ID('dbo.sp_Loan_Account_Link', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Loan_Account_Link AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Loan_Account_Link
(
     @CompanyID      varchar(20)
    ,@LoanApprovalID int
    ,@AccountID      varchar(50)
)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Account_Master1 a
                   JOIN dbo.tb_loan_account_head h ON h.CompanyID = CONVERT(varchar(20), a.CompanyID) AND a.IsChildOf = h.HeadAccountID
                   WHERE CONVERT(varchar(20), a.CompanyID) = @CompanyID AND a.AccountID = @AccountID AND a.IsHeadAccount = 'N')
    BEGIN
        RAISERROR('The chosen account is not a transaction account of the loan groups.', 16, 1);
        RETURN 1;
    END

    UPDATE dbo.tb_member_loan_det SET LoanAccountID = @AccountID, LoanAccountOld = 0
    WHERE LoanApprovalID = @LoanApprovalID AND CONVERT(varchar(20), CompanyID) = @CompanyID;

    IF @@ROWCOUNT = 0
    BEGIN
        RAISERROR('The loan was not found.', 16, 1);
        RETURN 1;
    END
END
GO

/* ---- 5 lists for the Loan Register page: 1 = loans with their account, 2 = all accounts of the loan groups ---- */
IF OBJECT_ID('dbo.sp_Loan_Account_List', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Loan_Account_List AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Loan_Account_List
(
     @CompanyID varchar(20)
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT d.LoanApprovalID, a.AccountID, a.AccountTitle
    FROM dbo.tb_member_loan_det d
    JOIN dbo.Account_Master1 a ON a.AccountID = d.LoanAccountID AND CONVERT(varchar(20), a.CompanyID) = @CompanyID
    WHERE CONVERT(varchar(20), d.CompanyID) = @CompanyID;

    SELECT a.AccountID, a.AccountTitle, a.IsActive
    FROM dbo.Account_Master1 a
    WHERE CONVERT(varchar(20), a.CompanyID) = @CompanyID AND a.IsHeadAccount = 'N'
      AND a.IsChildOf IN (SELECT h.HeadAccountID FROM dbo.tb_loan_account_head h WHERE h.CompanyID = @CompanyID)
    ORDER BY a.AccountID;
END
GO

-- check 1: must show 4 rows for the company (Staff, H.E., Member, Wasahat) with the right group titles
SELECT h.CompanyID, h.LoanCategory, h.HeadAccountID, g.AccountTitle
FROM dbo.tb_loan_account_head h
LEFT JOIN dbo.Account_Master1 g ON g.AccountID = h.HeadAccountID AND CONVERT(varchar(20), g.CompanyID) = h.CompanyID
ORDER BY h.CompanyID, h.LoanCategory;

-- check 2: the old loans that still need their account (Loan Register -> Edit -> Receivable account)
SELECT d.LoanSerialNo, Borrower = COALESCE(NULLIF(d.BorrowerName, ''), m.MemberName), d.LoanCategory, d.ApprovedAmount
FROM dbo.tb_member_loan_det d LEFT JOIN dbo.tb_member_mst m ON m.memberId = d.MemberID
WHERE d.LoanAccountID IS NULL
ORDER BY d.LoanSerialNo;
GO

SET NOEXEC OFF;
GO
