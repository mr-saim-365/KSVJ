using System;
using System.Collections;
using System.Data;
using System.Globalization;

// The receivable account of a loan (Chart of Account, group 1308 LOAN MEMBERS & STAFF): opened automatically when the loan is saved.
//   sp_Loan_Account_Get   what the loan needs (linked already / existing account of the borrower / a new one)
//   clsChartOfAccount.SaveAccount   opens the account, the same way as the Chart of Account page (it gives the account id)
//   sp_Loan_Account_Link  writes the account on the loan (tb_member_loan_det.LoanAccountID)
// SQL: SQL\loan_receivable_account.sql. No voucher and no ledger line is written here.
public class clsLoanAccount : cls_Database
{
    private static readonly object Gate = new object();     // two loans saved at once must not open the same account twice

    // Makes sure the loan has its account. force = the user asked for "open automatically" (also for an old loan).
    // true: message is empty, or tells which account was opened / used. false: message is the reason (the loan itself is saved).
    // An old loan that is not linked yet is left alone: its account may already be in the chart.
    public static bool Ensure(string companyId, string loanId, bool force, out string message)
    {
        message = "";

        int id;
        if (!int.TryParse(loanId, out id) || id <= 0) { message = "the loan id is missing"; return false; }

        lock (Gate)
        {
            var db = new clsLoanAccount();
            DataRow r = db.Info(companyId, id, force);
            if (r == null) { message = db.ErrMessage; return false; }

            string account = Convert.ToString(r["AccountID"]), title = Convert.ToString(r["AccountTitle"]);

            switch (Convert.ToString(r["Status"]))
            {
                case "LINKED":
                case "OLD":
                case "NOTYET":
                    return true;

                case "FOUND":
                    if (!db.Link(companyId, id, account)) { message = db.ErrMessage; return false; }
                    message = "Linked to the borrower's account " + account + ".";
                    return true;

                case "NEW":
                    var coa = new clsChartOfAccount
                    {
                        CompanyId = companyId,
                        AccountId = "",
                        ParentId = Convert.ToString(r["HeadAccountID"]),
                        AccountTitle = title,
                        IsHeadAccount = "N",
                        IsActive = "Y"
                    };

                    if (!coa.SaveAccount()) { message = coa.ResultMessage; return false; }
                    if (string.IsNullOrEmpty(coa.AccountId)) { message = "the Chart of Account gave no account id"; return false; }
                    if (!db.Link(companyId, id, coa.AccountId)) { message = db.ErrMessage; return false; }

                    message = "Receivable account " + coa.AccountId + " opened: " + title;
                    return true;

                case "NOHEAD":
                    message = "there is no account group for the category " + Convert.ToString(r["LoanCategory"]) + " (tb_loan_account_head)";
                    return false;

                default:
                    message = "the loan was not found";
                    return false;
            }
        }
    }

    private DataRow Info(string companyId, int loanId, bool force)
    {
        try
        {
            var ds = new DataSet();
            if (!GetDataSet(ref ds, "exec sp_Loan_Account_Get @CompanyID=@C, @LoanApprovalID=@L, @Force=@F",
                    new Hashtable { { "@C", companyId ?? "" }, { "@L", loanId }, { "@F", force } }))
                return null;

            if (ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0) return ds.Tables[0].Rows[0];
            ErrMessage = "No answer from the database.";
            return null;
        }
        finally { CloseDatabase(); }
    }

    public bool Link(string companyId, int loanId, string accountId)
    {
        try
        {
            return Execute("exec sp_Loan_Account_Link @CompanyID=@C, @LoanApprovalID=@L, @AccountID=@A",
                new Hashtable { { "@C", companyId ?? "" }, { "@L", loanId }, { "@A", accountId ?? "" } });
        }
        finally { CloseDatabase(); }
    }

    // table 0: LoanApprovalID, AccountID, AccountTitle of the linked loans; table 1: the accounts of the loan groups
    public bool List(string companyId, ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds, "exec sp_Loan_Account_List @CompanyID=@C", new Hashtable { { "@C", companyId ?? "" } })
                && ds.Tables.Count > 1;
        }
        finally { CloseDatabase(); }
    }
}
