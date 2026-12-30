using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

// =================================================================
//  clsmembersLoan - PARTIAL CONVERSION
//  Only LoadMemberLoan, InsertLoanDet, and UpdateLoanDet are
//  converted here (the Loan Approval add/edit form). Load
//  LoanPaymentAndReceived belongs to the separate "Payment/Recovery"
//  page, deferred to its own turn.
//
//  KNOWN GAP (flagged, not fixed): sp_tb_member_loan_det_ins/_upd
//  both accept @TransType and @PaymentDate and use them in the
//  INSERT/UPDATE, but this class has no corresponding properties and
//  never sends them - both will always be written as NULL. This
//  matches the original VB exactly; not invented or changed here
//  since there's no way to know what values they should hold.
// =================================================================
public class clsmembersLoan : cls_Database
{
    private readonly DateTimeFormatInfo InputFormat = new DateTimeFormatInfo();

    public string LoanApprovalID { get; set; }
    public string CompanyID { get; set; }
    public string TransDate { get; set; }
    public string MemberID { get; set; }
    public string RequestDate { get; set; }
    public string ApprovedOn { get; set; }
    public string LoanApprovedBy { get; set; }
    public string LoanFor { get; set; }
    public string MemberChildID { get; set; }
    public string EducationTitle { get; set; }
    public string EducationCenterName { get; set; }
    public string EducationDuration { get; set; }
    public string FirstRecomendation { get; set; }
    public string SecondRecomendation { get; set; }
    public string FirstRecomendation1 { get; set; }
    public string SecondRecomendation1 { get; set; }
    public string RequestAmount { get; set; }
    public string ApprovedAmount { get; set; }
    public string NoOfSemesters { get; set; }
    public string PerSemesters { get; set; }
    public string CurrentStatus { get; set; }
    public string RecoveryStartingMonth { get; set; }
    public string NoOfInstalment { get; set; }
    public string InstalmentAmt { get; set; }
    public string InstalmentPlan { get; set; }
    public string DocID { get; set; }
    public string EuducationSupportID { get; set; }
    public string AmtPaid { get; set; }
    public string AmtReceived { get; set; }
    public string Locked { get; set; }
    public string SupportName { get; set; }
    public string MemberName { get; set; }
    public string MemberShipNo { get; set; }
    public string MemberFatherName { get; set; }
    public string FamilyName { get; set; }
    public string MemberShipDate { get; set; }
    public string ApprovedBy { get; set; }

    public clsmembersLoan()
    {
        InputFormat.ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY;
        InputFormat.LongDatePattern = modGeneral.LONGDATEFORMATDISPLAY;
    }

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    private static string SafeStr(SqlDataReader rs, int index)
    {
        return rs[index] == DBNull.Value ? "" : rs[index].ToString();
    }

    private static string SafeDate(SqlDataReader rs, string column)
    {
        object raw = rs[column];
        if (raw == DBNull.Value) return "";
        return DateTime.TryParse(raw.ToString(), out DateTime dt)
            ? dt.ToString(modGeneral.SHORTDATEFORMATDISPLAY)
            : "";
    }

    private string DateLit(string dateStr)
    {
        if (string.IsNullOrEmpty(dateStr))
            return "NULL";

        DateTime dt = DateTime.Parse(dateStr, InputFormat);
        return modGeneral.gFixQuotes(dt.ToString(modGeneral.SQLLONGDATEFORMAT));
    }

    public bool LoadMemberLoan()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_tb_member_loan_det_sel "
                          + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                          + ", @LoanApprovalID=" + modGeneral.gFixQuotes(LoanApprovalID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            LoanApprovalID = SafeStr(rs, "LoanApprovalID");
            CompanyID = SafeStr(rs, "CompanyID");
            MemberID = SafeStr(rs, "MemberID");
            MemberName = SafeStr(rs, "MemberName");
            MemberShipNo = SafeStr(rs, "MemberShipNo");
            MemberFatherName = SafeStr(rs, "MemberFatherName");
            FamilyName = SafeStr(rs, "FamilyName");
            LoanApprovedBy = SafeStr(rs, "LoanApprovedBy");
            ApprovedBy = SafeStr(rs, "Approvedby");
            LoanFor = SafeStr(rs, "LoanFor");
            MemberChildID = SafeStr(rs, "memberChildID");
            EducationTitle = SafeStr(rs, "EducationTitle");
            EducationCenterName = SafeStr(rs, "EducationCenterName");
            EducationDuration = SafeStr(rs, "EducationDuration");
            FirstRecomendation = SafeStr(rs, "FirstRecomendation");
            SecondRecomendation = SafeStr(rs, "SecondRecomendation");
            FirstRecomendation1 = SafeStr(rs, "FirstRecomendation1");
            SecondRecomendation1 = SafeStr(rs, "SecondRecomendation1");
            RequestAmount = SafeStr(rs, "RequestAmount");
            ApprovedAmount = SafeStr(rs, "ApprovedAmount");
            NoOfSemesters = SafeStr(rs, "NoOfSemesters");
            PerSemesters = SafeStr(rs, "PerSemesters");
            CurrentStatus = SafeStr(rs, "CurrentStatus");
            NoOfInstalment = SafeStr(rs, "NoOfInstalment");
            InstalmentAmt = SafeStr(rs, "InstalmentAmt");
            InstalmentPlan = SafeStr(rs, "InstalmentPlan");
            AmtPaid = SafeStr(rs, "AmtPaid");
            AmtReceived = SafeStr(rs, "AmtReceived");
            DocID = SafeStr(rs, "DocID");
            EuducationSupportID = SafeStr(rs, "EuducationSupportID");
            Locked = SafeStr(rs, "Locked");
            SupportName = SafeStr(rs, "SupportName");

            MemberShipDate = SafeDate(rs, "MemberShipDate");
            TransDate = SafeDate(rs, "TransDate");
            RequestDate = SafeDate(rs, "RequestDate");
            ApprovedOn = SafeDate(rs, "ApprovedOn");
            RecoveryStartingMonth = SafeDate(rs, "RecoveryStartingMonth");

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool UpdateLoanDet()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_loan_det_upd "
                        + " @LoanApprovalID=" + modGeneral.gFixQuotes(LoanApprovalID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @LoanApprovedBy=" + modGeneral.gFixQuotes(LoanApprovedBy)
                        + ", @LoanFor=" + modGeneral.gFixQuotes(LoanFor)
                        + ", @memberChildID=" + modGeneral.gFixQuotes(MemberChildID)
                        + ", @EducationTitle=" + modGeneral.gFixQuotes(EducationTitle)
                        + ", @EducationCenterName=" + modGeneral.gFixQuotes(EducationCenterName)
                        + ", @EducationDuration=" + modGeneral.gFixQuotes(EducationDuration)
                        + ", @FirstRecomendation=" + modGeneral.gFixQuotes(FirstRecomendation)
                        + ", @SecondRecomendation=" + modGeneral.gFixQuotes(SecondRecomendation)
                        + ", @RequestAmount=" + modGeneral.gFixQuotes(RequestAmount)
                        + ", @ApprovedAmount=" + modGeneral.gFixQuotes(ApprovedAmount)
                        + ", @NoOfSemesters=" + modGeneral.gFixQuotes(NoOfSemesters)
                        + ", @PerSemesters=" + modGeneral.gFixQuotes(PerSemesters)
                        + ", @CurrentStatus=" + modGeneral.gFixQuotes(CurrentStatus)
                        + ", @NoOfInstalment=" + modGeneral.gFixQuotes(NoOfInstalment)
                        + ", @InstalmentPlan=" + modGeneral.gFixQuotes(InstalmentPlan)
                        + ", @InstalmentAmt=" + modGeneral.gFixQuotes(InstalmentAmt)
                        + ", @DocID=" + modGeneral.gFixQuotes(DocID)
                        + ", @EuducationSupportID=" + modGeneral.gFixQuotes(EuducationSupportID)
                        + ", @Locked=" + modGeneral.gFixQuotes(Locked)
                        + ", @TransDate=" + DateLit(TransDate)
                        + ", @ApprovedOn=" + DateLit(ApprovedOn)
                        + ", @RequestDate=" + DateLit(RequestDate)
                        + ", @RecoveryStartingMonth=" + DateLit(RecoveryStartingMonth);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                LoanApprovalID = SafeStr(rs, 0);

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool InsertLoanDet()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_loan_det_ins "
                        + " @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @LoanApprovedBy=" + modGeneral.gFixQuotes(LoanApprovedBy)
                        + ", @LoanFor=" + modGeneral.gFixQuotes(LoanFor)
                        + ", @memberChildID=" + modGeneral.gFixQuotes(MemberChildID)
                        + ", @EducationTitle=" + modGeneral.gFixQuotes(EducationTitle)
                        + ", @EducationCenterName=" + modGeneral.gFixQuotes(EducationCenterName)
                        + ", @EducationDuration=" + modGeneral.gFixQuotes(EducationDuration)
                        + ", @FirstRecomendation=" + modGeneral.gFixQuotes(FirstRecomendation)
                        + ", @SecondRecomendation=" + modGeneral.gFixQuotes(SecondRecomendation)
                        + ", @RequestAmount=" + modGeneral.gFixQuotes(RequestAmount)
                        + ", @ApprovedAmount=" + modGeneral.gFixQuotes(ApprovedAmount)
                        + ", @NoOfSemesters=" + modGeneral.gFixQuotes(NoOfSemesters)
                        + ", @PerSemesters=" + modGeneral.gFixQuotes(PerSemesters)
                        + ", @CurrentStatus=" + modGeneral.gFixQuotes(CurrentStatus)
                        + ", @NoOfInstalment=" + modGeneral.gFixQuotes(NoOfInstalment)
                        + ", @InstalmentPlan=" + modGeneral.gFixQuotes(InstalmentPlan)
                        + ", @InstalmentAmt=" + modGeneral.gFixQuotes(InstalmentAmt)
                        + ", @DocID=" + modGeneral.gFixQuotes(DocID)
                        + ", @EuducationSupportID=" + modGeneral.gFixQuotes(EuducationSupportID)
                        + ", @Locked=" + modGeneral.gFixQuotes(Locked)
                        + ", @TransDate=" + DateLit(TransDate)
                        + ", @ApprovedOn=" + DateLit(ApprovedOn)
                        + ", @RequestDate=" + DateLit(RequestDate)
                        + ", @RecoveryStartingMonth=" + DateLit(RecoveryStartingMonth);

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no LoanApprovalID was returned by the stored procedure.";
                return false;
            }

            LoanApprovalID = SafeStr(rs, 0);
            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }
}
