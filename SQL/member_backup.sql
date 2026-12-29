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
