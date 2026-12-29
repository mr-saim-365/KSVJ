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
