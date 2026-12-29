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
