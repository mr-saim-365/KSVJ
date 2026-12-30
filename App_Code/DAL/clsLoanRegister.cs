using System;
using System.Data;

// Loan Register (Member menu) and Loan Reports (Reports menu): every loan of the Jamat - members, their children (H.E.),
// staff and other borrowers - with guarantors, paid / received / balance.
// The pages call this class, the class calls the stored procedures (SQL/loan_register.sql):
//   sp_Loan_Register_List      every loan (or one) with borrower, guarantors, totals, last receipt, status
//   sp_Loan_Register_Save      add / edit a loan
//   sp_Loan_Register_Delete    delete a loan without payments
//   sp_Loan_Register_Lookups   members, staff, children of a member
//   sp_Loan_Report_Monthly     paid / received per loan and month for a period (+ the balance before it)
// Payments and recoveries stay on the Payment / Recovery page (clsmemberLoans, tb_member_loan_payment:
// Credit = paid to the borrower, Debit = received from the borrower).
public class clsLoanRegister : cls_Database
{
    public string CompanyID { get; set; }
    public string LoanApprovalID { get; set; }
    public string LoanSerialNo { get; set; }
    public string LoanCategory { get; set; }
    public string MemberID { get; set; }
    public string MemberChildID { get; set; }
    public string EmployeeID { get; set; }
    public string BorrowerName { get; set; }
    public string BorrowerFatherName { get; set; }
    public string BorrowerContact { get; set; }
    public string LoanFor { get; set; }
    public string RequestDate { get; set; }             // yyyy-MM-dd
    public string ApprovedOn { get; set; }              // yyyy-MM-dd
    public string RequestAmount { get; set; }
    public string ApprovedAmount { get; set; }
    public string RecoveryStartingMonth { get; set; }   // yyyy-MM-dd
    public string InstalmentPlan { get; set; }
    public string InstalmentAmt { get; set; }
    public string CurrentStatus { get; set; }
    public string Guarantor1Name { get; set; }
    public string Guarantor1Contact { get; set; }
    public string Guarantor1Amount { get; set; }
    public string Guarantor2Name { get; set; }
    public string Guarantor2Contact { get; set; }
    public string Guarantor2Amount { get; set; }
    public string BondPaper { get; set; }
    public string AdvanceCheques { get; set; }
    public string PreviousLoanAmount { get; set; }
    public string Remarks { get; set; }

    // list filters
    public string Category { get; set; }                // Staff | H.E. | Member | Wasahat, empty = all
    public string Status { get; set; }                  // Running | Cleared | Not paid, empty = all
    public string AsAt { get; set; }                    // yyyy-MM-dd, empty = everything

    public static readonly string[] Categories = { "Staff", "H.E.", "Member", "Wasahat" };

    public bool List(ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds, "exec sp_Loan_Register_List"
                + " @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                + ",@LoanApprovalID=" + modGeneral.gFixQuotes(LoanApprovalID)
                + ",@Category=" + modGeneral.gFixQuotes(Category)
                + ",@Status=" + modGeneral.gFixQuotes(Status)
                + ",@AsAt=" + modGeneral.gFixQuotes(AsAt));
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    // Add (LoanApprovalID empty) or edit; LoanApprovalID holds the loan afterwards
    public bool Save()
    {
        try
        {
            var ds = new DataSet();

            bool ok = GetDataSet(ref ds, "exec sp_Loan_Register_Save"
                + " @LoanApprovalID=" + modGeneral.gFixQuotes(LoanApprovalID)
                + ",@CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                + ",@LoanSerialNo=" + modGeneral.gFixQuotes(LoanSerialNo)
                + ",@LoanCategory=" + modGeneral.gFixQuotes(LoanCategory)
                + ",@MemberID=" + modGeneral.gFixQuotes(MemberID)
                + ",@memberChildID=" + modGeneral.gFixQuotes(MemberChildID)
                + ",@EmployeeID=" + modGeneral.gFixQuotes(EmployeeID)
                + ",@BorrowerName=" + modGeneral.gFixQuotes(BorrowerName)
                + ",@BorrowerFatherName=" + modGeneral.gFixQuotes(BorrowerFatherName)
                + ",@BorrowerContact=" + modGeneral.gFixQuotes(BorrowerContact)
                + ",@LoanFor=" + modGeneral.gFixQuotes(LoanFor)
                + ",@RequestDate=" + modGeneral.gFixQuotes(RequestDate)
                + ",@ApprovedOn=" + modGeneral.gFixQuotes(ApprovedOn)
                + ",@RequestAmount=" + modGeneral.gFixQuotes(RequestAmount)
                + ",@ApprovedAmount=" + modGeneral.gFixQuotes(ApprovedAmount)
                + ",@RecoveryStartingMonth=" + modGeneral.gFixQuotes(RecoveryStartingMonth)
                + ",@InstalmentPlan=" + modGeneral.gFixQuotes(InstalmentPlan)
                + ",@InstalmentAmt=" + modGeneral.gFixQuotes(InstalmentAmt)
                + ",@CurrentStatus=" + modGeneral.gFixQuotes(CurrentStatus)
                + ",@Guarantor1Name=" + modGeneral.gFixQuotes(Guarantor1Name)
                + ",@Guarantor1Contact=" + modGeneral.gFixQuotes(Guarantor1Contact)
                + ",@Guarantor1Amount=" + modGeneral.gFixQuotes(Guarantor1Amount)
                + ",@Guarantor2Name=" + modGeneral.gFixQuotes(Guarantor2Name)
                + ",@Guarantor2Contact=" + modGeneral.gFixQuotes(Guarantor2Contact)
                + ",@Guarantor2Amount=" + modGeneral.gFixQuotes(Guarantor2Amount)
                + ",@BondPaper=" + modGeneral.gFixQuotes(BondPaper)
                + ",@AdvanceCheques=" + modGeneral.gFixQuotes(AdvanceCheques)
                + ",@PreviousLoanAmount=" + modGeneral.gFixQuotes(PreviousLoanAmount)
                + ",@Remarks=" + modGeneral.gFixQuotes(Remarks));

            if (!ok)
                return false;

            if (ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0)
                LoanApprovalID = Convert.ToString(ds.Tables[0].Rows[0]["LoanApprovalID"]);

            return true;
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool Delete()
    {
        // moved to the recycle bin (clsRecycleBin); refused when posted or in use
        var bin = new clsRecycleBin();
        if (bin.Remove("loan", LoanApprovalID)) return true;
        ErrMessage = bin.ErrMessage;
        return false;
    }

    // what: members | staff | children (of MemberID); columns: the id, Text
    public bool Lookups(string what, ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds, "exec sp_Loan_Register_Lookups"
                + " @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                + ",@What=" + modGeneral.gFixQuotes(what)
                + ",@MemberID=" + modGeneral.gFixQuotes(MemberID));
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool Monthly(DateTime from, DateTime to, ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds, "exec sp_Loan_Report_Monthly"
                + " @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                + ",@DateFrom=" + modGeneral.gFixQuotes(from.ToString("yyyyMMdd"))          // yyyyMMdd: read the same under any DATEFORMAT
                + ",@DateTo=" + modGeneral.gFixQuotes(to.ToString("yyyyMMdd"))
                + ",@LoanApprovalID=" + modGeneral.gFixQuotes(LoanApprovalID));
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }
}
