using System;
using System.Data;

// Voucher entry (Payment / Receipt / Journal). Page -> clsVoucherEntry -> Account_Voucher_Get / _Save / _Post / _Unpost / _Delete
// (SQL/vouchers_entry.sql). Every write procedure answers with one row: Result (OK / ERR), Message, VoucherId.
public class clsVoucherEntry : cls_Database
{
    public string CompanyId { get; set; }
    public string UserId { get; set; }
    public string CountryId { get; set; }
    public string RoleId { get; set; }          // 1 = Admin (the only role that may unpost)

    public string ResultMessage { get; set; }
    public string SavedVoucherId { get; set; }

    private static string Q(string s)
    {
        return s == null || s.Trim().Length == 0 ? "NULL" : "N'" + s.Replace("'", "''") + "'";
    }

    // the active transaction accounts a voucher line can use: AccountID, AccountTitle, IsCashBank (1306* cash, 1307* bank)
    public bool LoadAccounts(ref DataSet rs)
    {
        string sSQL = "select AccountID, AccountTitle, IsCashBank = case when AccountID like '1306%' or AccountID like '1307%' then 1 else 0 end "
                    + "from Account_Master1 where CompanyID = " + Q(CompanyId) + " and IsHeadAccount = 'N' and IsActive = 'Y' order by AccountID";
        return Run(ref rs, sSQL);
    }

    // result set 1 = header, result set 2 = lines
    public bool LoadVoucher(string voucherId, ref DataSet rs)
    {
        return Run(ref rs, "exec Account_Voucher_Get @CompanyID=" + Q(CompanyId) + ", @VoucherId=" + Q(voucherId));
    }

    // voucherId blank = add. linesJson = [{"account","narration","chequeNo","chequeDate","debit","credit"}]
    public bool Save(string voucherId, string type, string date, string bankAccountId, string payMode, string narration,
                     string reference, string linesJson, bool post)
    {
        DateTime d;
        if (!DateTime.TryParseExact(date, modGeneral.SHORTDATEFORMATDISPLAY, System.Globalization.CultureInfo.InvariantCulture,
                                    System.Globalization.DateTimeStyles.None, out d))
        {
            ResultMessage = "Enter the voucher date as dd-MM-yyyy.";
            return false;
        }

        string sSQL = "exec Account_Voucher_Save"
                    + " @CompanyID=" + Q(CompanyId)
                    + ", @VoucherId=" + (string.IsNullOrWhiteSpace(voucherId) ? "NULL" : Q(voucherId))
                    + ", @VoucherType=" + Q(type)
                    + ", @VoucherDate='" + d.ToString(modGeneral.SQLSHORTDATEFORMAT) + "'"
                    + ", @BankAccountId=" + Q(bankAccountId)
                    + ", @PayMode=" + Q(payMode)
                    + ", @Narration=" + Q(narration)
                    + ", @Reference=" + Q(reference)
                    + ", @CountryId=" + Q(CountryId)
                    + ", @UserId=" + Q(UserId)
                    + ", @Lines=" + Q(linesJson)
                    + ", @Post=" + (post ? "1" : "0");

        return Answer(sSQL);
    }

    public bool Post(string voucherId)
    {
        return Answer("exec Account_Voucher_Post @CompanyID=" + Q(CompanyId) + ", @VoucherId=" + Q(voucherId) + ", @UserId=" + Q(UserId));
    }

    public bool Unpost(string voucherId)
    {
        if (RoleId != "1")
        {
            ResultMessage = "Only the Admin can unpost a voucher.";
            return false;
        }

        // the voucher of a loan entry is changed on the loan page only, otherwise the loan and the accounts would differ
        var ds = new DataSet();
        if (!Run(ref ds, "select top 1 LoanApprovalID from tb_member_loan_payment where convert(varchar(50), VoucherId) = " + Q(voucherId)) || ds.Tables.Count == 0)
        {
            ResultMessage = ErrMessage;
            return false;
        }
        if (ds.Tables[0].Rows.Count > 0)
        {
            ResultMessage = "This voucher belongs to a loan entry. Change or delete the entry on Loan Register, Payment / Recovery.";
            return false;
        }

        return Answer("exec Account_Voucher_Unpost @CompanyID=" + Q(CompanyId) + ", @VoucherId=" + Q(voucherId) + ", @UserId=" + Q(UserId));
    }

    public bool Delete(string voucherId)
    {
        // moved to the recycle bin with its lines (clsRecycleBin); refused when posted or the year is closed
        var bin = new clsRecycleBin();
        bool done = bin.Remove("voucher", voucherId);
        ResultMessage = done ? "Voucher deleted." : bin.ErrMessage;
        return done;
    }

    // Loan accounts get their vouchers from the loan page from the start date on (loan_voucher_posting.sql). Returns the title of such
    // an account when the lines use one, "" otherwise. linesJson as in Save; date dd-MM-yyyy.
    public string LoanAccountUsed(string date, string linesJson)
    {
        DateTime d;
        if (!DateTime.TryParseExact(date, modGeneral.SHORTDATEFORMATDISPLAY, System.Globalization.CultureInfo.InvariantCulture,
                                    System.Globalization.DateTimeStyles.None, out d))
            return "";

        var ds = new DataSet();
        bool ok = Run(ref ds, "select top 1 a.AccountTitle from openjson(" + Q(linesJson) + ") with (account varchar(50)) l "
            + "join Account_Master1 a on a.AccountID = l.account and convert(varchar(20), a.CompanyID) = " + Q(CompanyId)
            + " join tb_member_loan_det n on n.LoanAccountID = a.AccountID and convert(varchar(20), n.CompanyID) = " + Q(CompanyId)
            + " join tb_loan_posting_setting s on s.CompanyID = " + Q(CompanyId) + " and s.StartDate <= '" + d.ToString("yyyyMMdd") + "'");

        return ok && ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0 ? Convert.ToString(ds.Tables[0].Rows[0][0]) : "";
    }

    // runs a write procedure; true when it answered OK. ResultMessage = its message, SavedVoucherId = the voucher id
    private bool Answer(string sSQL)
    {
        DataSet ds = new DataSet();

        if (!Run(ref ds, sSQL) || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            ResultMessage = string.IsNullOrEmpty(ErrMessage) ? "No answer from the database." : ErrMessage;
            return false;
        }

        DataRow r = ds.Tables[0].Rows[0];
        ResultMessage = Convert.ToString(r[1]);
        SavedVoucherId = Convert.ToString(r[2]);

        return Convert.ToString(r[0]) == "OK";
    }

    private bool Run(ref DataSet rs, string sSQL)
    {
        try
        {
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
}
