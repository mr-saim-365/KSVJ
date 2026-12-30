using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

// =================================================================
//  clsmemberLoans - PARTIAL CONVERSION
//  Converted here: LoadMembersLoan (main list grid on the Loan
//  Approval page) and, now that we're building the Payment/Recovery
//  page, LoadMembersLoanPaymentRunningBalance, InsertLoanPaymentOr
//  Recovery, plus two NEW methods (UpdateLoanPaymentOrRecovery,
//  DeleteLoanPayment) that don't exist in the original VB class at
//  all - see the "Edit/Delete were dead in the original" note below.
//
//  LoadMembersLoanPayment (the non-running-balance variant) has no
//  caller in either page built so far and is intentionally NOT
//  converted.
//
//  DROPPED entirely (not converted): LoadMemberMst and
//  LoadMemberMstMemberID/memberWithFamilyName were either redundant
//  with clsmembers.LoadMemberMst (already built and trusted) or
//  entirely commented-out dead code with no executable body in the
//  original VB. InsertWifeDet was dropped too - it's a copy-paste
//  mistake in the original that calls sp_tb_member_wife_det_ins and
//  sets loan fields onto what's actually a wife-record insert; not a
//  real method for this class.
//
//  IMPORTANT: on the original member_loans_payment.aspx, Edit and
//  Delete were both completely dead - lnkEdit_Click and
//  lnkDeletePayment_Click were empty method bodies with no Handles
//  clause, and the grid's Delete button had no OnClick at all. Only
//  Insert (via the "Payment"/"Receipt" buttons) ever worked. Since
//  working _upd/_del procedures now exist, UpdateLoanPaymentOrRecovery
//  and DeleteLoanPayment are added here as genuinely new, functional
//  methods - not a faithful translation of dead code, a real fix.
//
//  KNOWN GAP (flagged, not fixed): ChequeOrCash is accepted by all
//  four loan-payment procedures but the original never populated it,
//  and this page has no Cash/Cheque toggle control to derive it from
//  (unlike the Fee Receipt page's radio buttons). Left unset here too.
// =================================================================
public class clsmemberLoans : cls_Database
{
    private readonly DateTimeFormatInfo InputFormat = new DateTimeFormatInfo();

    public string LoanApprovalID { get; set; }
    public string CompanyID { get; set; }
    public string MemberID { get; set; }
    public string MemberChildID { get; set; }
    public string FamilyID { get; set; }
    public string DaughterOfJamat { get; set; }
    public string Gender { get; set; }
    public string LoanFor { get; set; }
    public string LoanPaymentID { get; set; }
    public string TransDate { get; set; }
    public string ChequeDate { get; set; }
    public string ChequeNo { get; set; }
    public string ChequeOrCash { get; set; }
    public string Debit { get; set; }
    public string Credit { get; set; }
    public string Narration { get; set; }
    public string Locked { get; set; }
    public string VoucherId { get; set; }

    public clsmemberLoans()
    {
        InputFormat.ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY;
        InputFormat.LongDatePattern = modGeneral.LONGDATEFORMATDISPLAY;
    }

    private static string SafeStr(SqlDataReader rs, int index)
    {
        return rs[index] == DBNull.Value ? "" : rs[index].ToString();
    }

    private string DateLit(string dateStr)
    {
        if (string.IsNullOrEmpty(dateStr))
            return "NULL";

        DateTime dt = DateTime.Parse(dateStr, InputFormat);
        return modGeneral.gFixQuotes(dt.ToString(modGeneral.SQLLONGDATEFORMAT));
    }

    public bool LoadMembersLoan(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_loan_det_sel "
                        + " @memberID=" + modGeneral.gFixQuotes(MemberID)
                        + " ,@MemberChildID=" + modGeneral.gFixQuotes(MemberChildID)
                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + " ,@LoanApprovalID=" + modGeneral.gFixQuotes(LoanApprovalID)
                        + " ,@FamilyID=" + modGeneral.gFixQuotes(FamilyID)
                        + " ,@DaughterOfJamat=" + modGeneral.gFixQuotes(DaughterOfJamat)
                        + " ,@Gender=" + modGeneral.gFixQuotes(Gender)
                        + " ,@LoanFor=" + modGeneral.gFixQuotes(LoanFor);

            return GetDataSet(ref rs, sSQL);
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

    public bool LoadMembersLoanPaymentRunningBalance(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_loan_payment_sel_RunningBalance "
                        + " @LoanPaymentID=" + modGeneral.gFixQuotes(LoanPaymentID)
                        + " ,@LoanApprovalID=" + modGeneral.gFixQuotes(LoanApprovalID)
                        + " ,@MemberID=" + modGeneral.gFixQuotes(MemberID);

            return GetDataSet(ref rs, sSQL);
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

    public bool InsertLoanPaymentOrRecovery()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_loan_payment_ins "
                        + " @ChequeNo=" + modGeneral.gFixQuotes(ChequeNo)
                        + ", @Debit=" + modGeneral.gFixQuotes(Debit)
                        + ", @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @LoanApprovalID=" + modGeneral.gFixQuotes(LoanApprovalID)
                        + ", @Credit=" + modGeneral.gFixQuotes(Credit)
                        + ", @Remarks=" + (Narration == null ? "NULL" : "N'" + Narration.Replace("'", "''") + "'")
                        + ", @Post=" + modGeneral.gFixQuotes(Locked)
                        + ", @ChequeDate=" + DateLit(ChequeDate)
                        + ", @TransDate=" + DateLit(TransDate);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                LoanPaymentID = SafeStr(rs, 0);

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

    /// <summary>
    /// NEW - no equivalent existed in the original VB class (Edit was dead on
    /// the page it would have served). Wraps the now-provided
    /// sp_tb_member_loan_payment_upd.
    /// </summary>
    public bool UpdateLoanPaymentOrRecovery()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_loan_payment_upd "
                        + " @LoanPaymentID=" + modGeneral.gFixQuotes(LoanPaymentID)
                        + ", @LoanApprovalID=" + modGeneral.gFixQuotes(LoanApprovalID)
                        + ", @Post=" + modGeneral.gFixQuotes(Locked)
                        + ", @VoucherId=" + modGeneral.gFixQuotes(VoucherId)
                        + ", @Debit=" + modGeneral.gFixQuotes(Debit)
                        + ", @Credit=" + modGeneral.gFixQuotes(Credit)
                        + ", @ChequeOrCash=" + modGeneral.gFixQuotes(ChequeOrCash)
                        + ", @ChequeNo=" + modGeneral.gFixQuotes(ChequeNo)
                        + ", @ChequeDate=" + DateLit(ChequeDate)
                        + ", @TransDate=" + DateLit(TransDate)
                        // an emptied note is sent as '', so it is cleared; NULL would keep the old one
                        + ", @Remarks=" + (Narration == null ? "NULL" : "N'" + Narration.Replace("'", "''") + "'");

            if (!GetData(ref rs, sSQL))
                return false;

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

    /// <summary>
    /// NEW - no equivalent existed in the original VB class (Delete was dead
    /// on the page it would have served). Wraps the now-provided
    /// sp_tb_member_loan_payment_del.
    /// </summary>
    public bool DeleteLoanPayment()
    {
        // moved to the recycle bin (clsRecycleBin); refused when posted or in use
        var bin = new clsRecycleBin();
        if (bin.Remove("loanpayment", LoanPaymentID)) return true;
        ErrMessage = bin.ErrMessage;
        return false;
    }
}
