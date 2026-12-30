using System;
using System.Collections;
using System.Data;

// Permanent removal of a member (super user only, checked by the caller). The ordinary Delete only sets Del = '1'.
//
// A member with money or other history is never removed: fee payments or posted fee vouchers, account
// transactions and vouchers, loans, education support, online payments, grave allotment, elections.
// Unpaid fee charges are not payment history: they go with the member, as do the profile records.
// Loan guarantors are stored as typed names only, so they cannot be checked here.
public class clsMemberPurge : cls_Database
{
    public string MemberID { get; set; }
    public string CompanyID { get; set; }

    /// <summary>The members removed with the ordinary Delete (Del = 1).</summary>
    public bool LoadDeleted(ref DataSet ds)
    {
        try
        {
            int company;
            if (!int.TryParse(CompanyID, out company)) { ErrMessage = "Unknown company."; return false; }

            return GetDataSet(ref ds,
                "SELECT memberId AS MemberID, MemberShipNo, MemberName, MemberFatherName, CNICNo, CellNo " +
                "FROM tb_member_mst WHERE Del = 1 AND CompanyID = @CompanyID ORDER BY MemberShipNo",
                new Hashtable { { "@CompanyID", company } });
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            CloseDatabase();
        }
    }

    /// <summary>Puts a deleted member back, unless the CNIC or membership number has meanwhile gone to another member.</summary>
    public bool Restore()
    {
        return Run(RestoreSql);
    }

    /// <summary>True when the member was removed. Otherwise ErrMessage says why, and nothing was changed.</summary>
    public bool Purge()
    {
        return Run(Sql);
    }

    // both scripts answer with one text: empty when done, otherwise why nothing was changed
    private bool Run(string script)
    {        int id, company;
        if (!int.TryParse(MemberID, out id) || id <= 0 || !int.TryParse(CompanyID, out company))
        {
            ErrMessage = "Unknown member.";
            return false;
        }

        try
        {
            DataSet ds = new DataSet();
            if (!GetDataSet(ref ds, script, new Hashtable { { "@ID", id }, { "@CompanyID", company } }))
                return false;

            string reason = ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0
                ? Convert.ToString(ds.Tables[0].Rows[0][0])
                : "No answer from the database.";

            if (reason.Length == 0) return true;

            ErrMessage = reason;
            return false;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            CloseDatabase();
        }
    }

    private const string RestoreSql = @"
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;

DECLARE @key VARCHAR(100), @no VARCHAR(100), @other VARCHAR(600);

BEGIN TRAN;

SELECT @key = dbo.fn_CnicKey(CNICNo), @no = MemberShipNo
FROM tb_member_mst WITH (UPDLOCK) WHERE memberId = @ID AND CompanyID = @CompanyID AND Del = 1;

IF @@ROWCOUNT = 0
BEGIN
    ROLLBACK;
    SELECT 'This member is not in the deleted list.';
    RETURN;
END

SELECT TOP 1 @other = MemberShipNo + ' - ' + ISNULL(MemberName, '')
FROM tb_member_mst
WHERE Del = 0 AND CompanyID = @CompanyID AND memberId <> @ID
  AND ((@key IS NOT NULL AND dbo.fn_CnicKey(CNICNo) = @key) OR (ISNULL(@no, '') <> '' AND MemberShipNo = @no));

IF @other IS NOT NULL
BEGIN
    ROLLBACK;
    SELECT 'Cannot restore: the same CNIC or membership number now belongs to ' + @other + '.';
    RETURN;
END

UPDATE tb_member_mst SET Del = 0 WHERE memberId = @ID AND CompanyID = @CompanyID;

COMMIT;
SELECT '';
";

    // checks and deletes run in one serializable transaction, so a payment posted meanwhile cannot slip through
    private const string Sql = @"
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;

DECLARE @found VARCHAR(1000) = '';
DECLARE @children TABLE (id INT PRIMARY KEY);

BEGIN TRAN;

IF NOT EXISTS (SELECT 1 FROM tb_member_mst WITH (UPDLOCK) WHERE memberId = @ID AND CompanyID = @CompanyID)
BEGIN
    ROLLBACK;
    SELECT 'Member not found.';
    RETURN;
END

INSERT INTO @children SELECT memberChildId FROM tb_member_child_det WHERE memberId = @ID;

IF EXISTS (SELECT 1 FROM tb_member_monthly_fee WHERE memberID = @ID AND (ISNULL(Credit, 0) <> 0 OR ISNULL(TRY_CONVERT(INT, VoucherID), 0) > 0))
    SET @found += ', fee payments';
IF EXISTS (SELECT 1 FROM tb_Member_Payment_Acc_Det WHERE MemberID = @ID)
   OR EXISTS (SELECT 1 FROM MemberOnlinePayment WHERE MemberID = @ID)
    SET @found += ', online or account payments';
IF EXISTS (SELECT 1 FROM Account_Transaction WHERE MemberId = @ID)
   OR EXISTS (SELECT 1 FROM Account_VoucherEMaster WHERE MemberId = @ID)
    SET @found += ', accounting vouchers';
IF EXISTS (SELECT 1 FROM tb_member_loan_det WHERE MemberID = @ID OR memberChildID IN (SELECT id FROM @children))
   OR EXISTS (SELECT 1 FROM tb_member_loan_payment WHERE MemberID = @ID)
    SET @found += ', loans';
IF EXISTS (SELECT 1 FROM tb_member_education_support WHERE memberID = @ID OR memberChildID IN (SELECT id FROM @children))
   OR EXISTS (SELECT 1 FROM tb_member_education_support_payment WHERE MemberID = @ID)
    SET @found += ', education support';
IF EXISTS (SELECT 1 FROM tb_Member_Grave_Det WHERE MemberID = @ID)
    SET @found += ', grave allotment';
IF EXISTS (SELECT 1 FROM tb_Election_Contributors WHERE MemberID = @ID OR RecommendedMemberID1 = @ID OR RecommendedMemberID2 = @ID)
   OR EXISTS (SELECT 1 FROM tb_Election_Votes_Cast WHERE VoterMemberID = @ID)
   OR EXISTS (SELECT 1 FROM tb_Election_Votes_Cast_List WHERE VoterMemberID = @ID)
    SET @found += ', election records';

IF @found <> ''
BEGIN
    ROLLBACK;
    SELECT 'Cannot delete permanently. This member has: ' + STUFF(@found, 1, 2, '') + '. Use Delete to deactivate instead.';
    RETURN;
END

-- the member's login is switched off
UPDATE User_mst SET IsActive = 0, IsDeleted = 1, DeletedDate = GETDATE() WHERE MemberId = CONVERT(VARCHAR(20), @ID);

-- links from other records to this member
UPDATE tb_member_mst SET memberChildID = NULL WHERE memberChildID IN (SELECT id FROM @children);
UPDATE tb_member_mst SET FatherMemberID = NULL WHERE FatherMemberID = @ID;
UPDATE tb_member_child_det SET MemberIDAlot = NULL, ChildMemberShipNo = NULL WHERE MemberIDAlot = @ID;

-- the member's own records
DELETE FROM tb_member_monthly_fee WHERE memberID = @ID;
DELETE FROM tb_member_doc WHERE MemberID = @ID;
DELETE FROM tb_member_wife_det WHERE memberId = @ID;
DELETE FROM tb_member_wife_det_temp WHERE memberId = @ID;
DELETE FROM tb_member_child_det WHERE memberId = @ID;
DELETE FROM tb_member_child_det_temp WHERE memberId = @ID;
DELETE FROM tb_member_living_det WHERE MemberId = @ID;
DELETE FROM tb_member_living_det_temp WHERE MemberId = @ID;
DELETE FROM tb_member_edu_det WHERE MemberID = @ID;
DELETE FROM tb_member_edu_det_temp WHERE MemberID = @ID;
DELETE FROM tb_member_professional_det WHERE MemberID = @ID;
DELETE FROM tb_member_professional_det_temp WHERE MemberID = @ID;
DELETE FROM tb_member_eduction_survey WHERE MemberID = @ID;
DELETE FROM tb_event_attendance WHERE MemberId = @ID;
DELETE FROM tb_member_mst_temp WHERE memberId = @ID;
DELETE FROM tb_member_mst WHERE memberId = @ID AND CompanyID = @CompanyID;

COMMIT;
SELECT '';
";
}
