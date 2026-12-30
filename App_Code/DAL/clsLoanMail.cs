using System;
using System.Collections;
using System.Data;
using System.Globalization;
using System.IO;
using System.Web;
using System.Web.Hosting;

// Email to the loan taker after a loan transaction (amount paid to them, or a repayment received), from the
// Payment / Recovery page. The address is the member's, or the employee's for a staff loan.
// Every mail goes into the email history with the tag "Loan".
public static class clsLoanMail
{
    public class Borrower
    {
        public string Name = "", Email = "", MemberId = "", SerialNo = "", LoanFor = "";
        public decimal Approved, Paid, Received;
        public decimal Balance { get { return Paid - Received; } }
    }

    public static Borrower Load(string loanId, string companyId)
    {
        var db = new cls_Database();
        try
        {
            var ds = new DataSet();
            const string sql =
                "SELECT l.LoanSerialNo, l.ApprovedAmount, l.MemberID, l.BorrowerName, m.MemberName, m.EmailID AS MemberEmail, " +
                "       e.EmailId AS StaffEmail, l.BorrowerEmail, s.SupportName, " +
                "       ISNULL((SELECT SUM(p.Credit) FROM tb_member_loan_payment p WHERE p.LoanApprovalID = l.LoanApprovalID), 0) AS Paid, " +
                "       ISNULL((SELECT SUM(p.Debit)  FROM tb_member_loan_payment p WHERE p.LoanApprovalID = l.LoanApprovalID), 0) AS Received " +
                "FROM tb_member_loan_det l " +
                "LEFT JOIN tb_member_mst m ON m.memberId = l.MemberID AND l.MemberID > 0 " +
                "LEFT JOIN Employee_mst e ON e.EmpId = l.EmployeeID " +
                "LEFT JOIN tb_member_support_mst s ON s.SupportID = l.LoanFor " +
                "WHERE l.LoanApprovalID = @L AND l.CompanyID = @C";

            if (!db.GetDataSet(ref ds, sql, new Hashtable { { "@L", loanId }, { "@C", companyId } }) || ds.Tables[0].Rows.Count == 0)
                return null;

            DataRow r = ds.Tables[0].Rows[0];
            string own = Text(r, "BorrowerEmail"), member = Text(r, "MemberEmail"), staff = Text(r, "StaffEmail");

            return new Borrower
            {
                Name = Text(r, "BorrowerName").Length > 0 ? Text(r, "BorrowerName") : Text(r, "MemberName"),
                Email = Valid(own) ? own : Valid(member) ? member : Valid(staff) ? staff : "",
                MemberId = Text(r, "MemberID"),
                SerialNo = Text(r, "LoanSerialNo"),
                LoanFor = Text(r, "SupportName"),
                Approved = Number(r, "ApprovedAmount"),
                Paid = Number(r, "Paid"),
                Received = Number(r, "Received")
            };
        }
        finally { db.CloseDatabase(); }
    }

    // sends the mail; returns "" when sent, otherwise the reason in plain words
    public static string Send(string loanId, string companyId, bool receipt, bool corrected, decimal amount,
                              string date, string chequeNo, string note)
    {
        bool started = false;
        string what = (receipt ? "Loan repayment received" : "Loan amount paid") + " - Rs. " + Money(amount);

        try
        {
            Borrower b = Load(loanId, companyId);
            if (b == null) return "the loan was not found";
            if (b.Email.Length == 0)
            {
                Skipped(b, what, "The borrower has no email address on record.");
                return "the borrower has no email address on record";
            }

            var cfg = clsEmailHelper.ReadSmtpSettings();
            string subject = (receipt ? "Loan repayment received" : "Loan amount paid") + (corrected ? " (corrected)" : "") +
                             " - Rs. " + Money(amount) + " - Loan # " + b.SerialNo;
            byte[] logo = Logo();

            started = true;
            clsSendImplicitSslEmail.SendEmail(cfg.Host, cfg.Port, cfg.Username, cfg.Password, cfg.FromAddress, "KSVJ Loan",
                b.Email, "", subject, Html(b, receipt, corrected, amount, date, chequeNo, note, logo != null),
                null, "", 1, cfg.IgnoreInvalidCert, "Loan", b.MemberId == "0" ? null : b.MemberId, logo, "ksvjlogo");

            return "";
        }
        catch (Exception ex)
        {
            if (!started) clsEmailHistory.NotSent("Loan", "", what, ex.Message, null);
            return ex.Message;
        }
    }

    // logs a loan email that was not sent (no address, or the box was unticked)
    public static void Skipped(Borrower b, string what, string reason)
    {
        clsEmailHistory.NotSent("Loan", b.Email, what + " - Loan # " + b.SerialNo + " - " + b.Name, reason, b.MemberId == "0" ? null : b.MemberId);
    }

    public static string Html(Borrower b, bool receipt, bool corrected, decimal amount, string date, string chequeNo, string note, bool logo)
    {
        string what = receipt ? "Repayment received" : "Loan amount paid";
        string intro = receipt ? "We have received your loan repayment. Thank you."
                               : "The following loan amount has been paid to you.";
        if (corrected) intro = "An entry on your loan has been corrected. The correct details are below.";

        Func<string, string, bool, string> row = (label, value, strong) =>
            "<tr><td style=\"padding:9px 14px;border-bottom:1px solid #e6e9f0;color:#5b6677\">" + label + "</td>" +
            "<td style=\"padding:9px 14px;border-bottom:1px solid #e6e9f0;text-align:right;color:#101828;" + (strong ? "font-weight:700" : "") + "\">" +
            HttpUtility.HtmlEncode(value) + "</td></tr>";

        return
            "<div style=\"background:#f2f4f8;padding:24px 12px;font-family:'Segoe UI',Arial,sans-serif;font-size:14px;color:#101828\">" +
            "<div style=\"max-width:560px;margin:0 auto;background:#ffffff;border:1px solid #dfe3ec;border-radius:10px;overflow:hidden\">" +
            "<div style=\"background:#0d1f3c;color:#ffffff;padding:18px 22px\">" +
            (logo ? "<img src=\"cid:ksvjlogo\" width=\"52\" height=\"52\" alt=\"\" style=\"float:left;margin-right:14px;border-radius:6px;background:#ffffff\">" : "") +
            "<div style=\"font-size:18px;font-weight:700\">Kathiawar Sunni Vohra Jamat</div>" +
            "<div style=\"font-size:12px;opacity:.8;margin-top:3px\">" + what + (corrected ? " - corrected" : "") + "</div><div style=\"clear:both\"></div></div>" +
            "<div style=\"padding:22px\">" +
            "<p style=\"margin:0 0 6px\">Assalam o Alaikum <b>" + HttpUtility.HtmlEncode(b.Name) + "</b>,</p>" +
            "<p style=\"margin:0 0 16px;color:#475467\">" + intro + "</p>" +
            "<div style=\"text-align:center;border:1px solid #dfe3ec;border-radius:8px;padding:14px;margin-bottom:16px\">" +
            "<div style=\"font-size:11px;letter-spacing:.12em;text-transform:uppercase;color:#667085\">" + what + "</div>" +
            "<div style=\"font-size:30px;font-weight:700;color:#0d1f3c\">Rs. " + Money(amount) + "</div>" +
            "<div style=\"font-size:12px;color:#667085\">" + HttpUtility.HtmlEncode(date) + "</div></div>" +
            "<table style=\"width:100%;border-collapse:collapse;border:1px solid #e6e9f0\">" +
            row("Loan #", b.SerialNo, false) +
            (b.LoanFor.Length > 0 ? row("Loan for", b.LoanFor, false) : "") +
            (chequeNo.Length > 0 ? row("Cheque #", chequeNo, false) : "") +
            (note.Length > 0 ? row("Note", note, false) : "") +
            row("Approved amount", "Rs. " + Money(b.Approved), false) +
            row("Total paid to you", "Rs. " + Money(b.Paid), false) +
            row("Total repaid", "Rs. " + Money(b.Received), false) +
            row("Balance payable", "Rs. " + Money(b.Balance), true) +
            "</table>" +
            "<p style=\"margin:18px 0 0;color:#475467\">If anything here does not match your record, please contact the Jamat office.</p>" +
            "</div>" +
            "<div style=\"border-top:1px solid #e6e9f0;padding:12px 22px;font-size:11px;color:#667085\">" +
            "553/C, Haji Suleman Haji Omer Street, Adamjee Nagar, K.C.H.S. Karachi-75350<br>This is a system generated email.</div>" +
            "</div></div>";
    }

    private static byte[] Logo()
    {
        string path = HostingEnvironment.MapPath("~/Images/Jamaat-Logo.jpeg");
        return path != null && File.Exists(path) ? File.ReadAllBytes(path) : null;
    }

    private static string Money(decimal d) { return d.ToString("#,##0.##", CultureInfo.InvariantCulture); }
    private static bool Valid(string mail) { return mail.IndexOf('@') > 0 && mail.LastIndexOf('.') > mail.IndexOf('@'); }
    private static string Text(DataRow r, string col) { return r[col] == DBNull.Value ? "" : Convert.ToString(r[col]).Trim(); }
    private static decimal Number(DataRow r, string col) { return r[col] == DBNull.Value ? 0 : Convert.ToDecimal(r[col]); }
}
