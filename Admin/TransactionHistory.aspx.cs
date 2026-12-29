using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.UI;
using System.Web.UI.WebControls;

// Member payments sent from Pay Now (MemberOnlinePayment), one grid with three
// tabs: Waiting for Confirmation, Acknowledged, Declined. The grid is paged
// and searched in the database, so it stays fast with thousands of payments.
//
// Acknowledge: the office picks the account the money was received in; the
// database then creates the receipt voucher, posts it to the ledger and marks
// the payment Acknowledged, all or nothing (the same receipt Donation History
// makes with Save & Lock, so it shows there too). Decline: the office types a
// reason; the member sees it. A decided payment is kept and moves tab.
public partial class Admin_TransactionHistory : System.Web.UI.Page
{
    private const int PageSize = 25;

    // which tab, search text and page the grid is on: kept across postbacks
    protected string ActiveTab
    {
        get { return (string)(ViewState["ActiveTab"] ?? "Waiting"); }
        set { ViewState["ActiveTab"] = value; }
    }

    private string SearchTextValue
    {
        get { return (string)(ViewState["Search"] ?? ""); }
        set { ViewState["Search"] = value; }
    }

    private int PageNo
    {
        get { return (int)(ViewState["PageNo"] ?? 1); }
        set { ViewState["PageNo"] = value; }
    }

    private int TotalCount
    {
        get { return (int)(ViewState["TotalCount"] ?? 0); }
        set { ViewState["TotalCount"] = value; }
    }

    private string CurrentCompanyId
    {
        get { return Session["CompanyId"]?.ToString(); }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            LoadTransactionHistory();
        }
    }


    // ---- the bank account the members pay into (Setup -> Member -> Online Payment Setup) ----

    private string _accountTitle;
    private bool _accountLoaded;

    // "AccountID - Title" of the company's online payment bank account (Setup -> Member ->
    // Online Payment Setup); null when it is not set up yet. (The database posts to the
    // saved account itself; this is for showing it.)
    private string OnlinePaymentAccountTitle
    {
        get
        {
            if (_accountLoaded)
                return _accountTitle;

            _accountLoaded = true;

            var setting = new clsOnlinePaymentSetting { CompanyID = CurrentCompanyId };

            if (!setting.Load() || string.IsNullOrEmpty(setting.DebitAccountID))
                return null;

            _accountTitle = clsMemberOnlinePayment.AccountText(setting.DebitAccountID, setting.DebitAccountTitle);

            return _accountTitle;
        }
    }
    // For the Acknowledge pop-up: the account's title as a JavaScript string, or null when not set up
    protected string OnlinePaymentAccountJson
    {
        get
        {
            string title = OnlinePaymentAccountTitle;

            return title == null
                ? "null"
                : new JavaScriptSerializer().Serialize(title).Replace("</", "<\\/");
        }
    }

    // ---- debit / credit accounts: decided by Setup > Member > Payment Type Accounts ----
    // R Account = the income account credited, Rv Account = the cash / bank account debited.

    private Dictionary<string, string[]> _typeAccounts;     // payment type name (lower case) -> { RvAccount id, RvAccount title }

    private string[] RvAccountFor(string paymentForName)
    {
        if (_typeAccounts == null)
        {
            _typeAccounts = new Dictionary<string, string[]>();

            var obj = new clsSupportAccount { CompanyID = CurrentCompanyId };
            var ds = new System.Data.DataSet();

            if (obj.LoadList("3", ref ds) && ds.Tables.Count > 0)
            {
                foreach (System.Data.DataRow r in ds.Tables[0].Rows)
                {
                    _typeAccounts[Convert.ToString(r["SupportName"]).Trim().ToLowerInvariant()] =
                        new[] { Convert.ToString(r["RvAccount"]).Trim(), Convert.ToString(r["RvTitle"]).Trim() };
                }
            }
        }

        string[] found;
        return _typeAccounts.TryGetValue((paymentForName ?? "").Trim().ToLowerInvariant(), out found) ? found : null;
    }

    // "AccountID - Title" of the debit account of a grid row, or "" when its payment type has no Rv Account
    protected string DebitAccountText(object dataItem)
    {
        var row = dataItem as System.Data.DataRowView;

        if (row == null || !row.Row.Table.Columns.Contains("PaymentForName"))
            return "";

        string[] rv = RvAccountFor(Convert.ToString(row["PaymentForName"]));

        return rv == null || rv[0].Length == 0 ? "" : clsMemberOnlinePayment.AccountText(rv[0], rv[1]);
    }
    // ---- load ----

    // Counts on the tabs, then the current page of the current tab
    private void LoadTransactionHistory()
    {
        BindTabCounts();
        BindGrid();
    }

    private void BindTabCounts()
    {
        int waiting = 0, acknowledged = 0, declined = 0;

        DataSet counts = new DataSet();

        if (new clsMemberOnlinePayment().LoadCounts(ref counts)
            && counts.Tables.Count > 0
            && counts.Tables[0].Rows.Count > 0)
        {
            DataRow row = counts.Tables[0].Rows[0];

            waiting = Convert.ToInt32(row["WaitingCount"]);
            acknowledged = Convert.ToInt32(row["AcknowledgedCount"]);
            declined = Convert.ToInt32(row["DeclinedCount"]);
        }

        SetTab(lnkTabWaiting, "Waiting", "fa-regular fa-clock", "Waiting for Confirmation", waiting);
        SetTab(lnkTabAcknowledged, "Acknowledged", "fa-regular fa-circle-check", "Acknowledged", acknowledged);
        SetTab(lnkTabDeclined, "Declined", "fa-regular fa-circle-xmark", "Declined", declined);
    }

    private void SetTab(LinkButton tab, string name, string icon, string title, int count)
    {
        tab.Text = "<i class='" + icon + " me-1'></i>" + title +
                   " <span class='txn-count'>" + count + "</span>";

        tab.CssClass = "txn-tab" + (ActiveTab == name ? " active" : "");
    }

    private void BindGrid()
    {
        var obj = new clsMemberOnlinePayment();

        DataSet ds = new DataSet();

        if (!obj.LoadPage(ActiveTab, SearchTextValue, PageNo, PageSize, ref ds)
            || ds.Tables.Count == 0)
        {
            toastrError(
                string.IsNullOrEmpty(obj.ErrMessage)
                    ? "Failed to load transaction history."
                    : obj.ErrMessage
            );

            rptTransactions.DataSource = null;
            rptTransactions.DataBind();

            TotalCount = 0;
            ShowPager();

            return;
        }

        DataTable dt = ds.Tables[0];

        // a page past the end (e.g. the last row of the last page was just
        // decided): go back to the last page that has rows
        if (dt.Rows.Count == 0 && PageNo > 1)
        {
            PageNo = PageNo - 1;
            BindGrid();
            return;
        }

        TotalCount = dt.Rows.Count > 0 ? Convert.ToInt32(dt.Rows[0]["TotalCount"]) : 0;

        rptTransactions.DataSource = dt;
        rptTransactions.DataBind();

        ShowPager();
    }

    private void ShowPager()
    {
        int pages = Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));

        if (TotalCount == 0)
        {
            lblPagerInfo.Text = string.IsNullOrEmpty(SearchTextValue)
                ? "No payments in this tab."
                : "No payments match your search.";
        }
        else
        {
            int from = (PageNo - 1) * PageSize + 1;
            int to = Math.Min(PageNo * PageSize, TotalCount);

            lblPagerInfo.Text = "Showing " + from + " to " + to + " of " + TotalCount;
        }

        lblPageNo.Text = "Page " + PageNo + " of " + pages;

        lnkPrev.Enabled = PageNo > 1;
        lnkNext.Enabled = PageNo < pages;

        lnkPrev.CssClass = "txn-page-btn" + (lnkPrev.Enabled ? "" : " disabled");
        lnkNext.CssClass = "txn-page-btn" + (lnkNext.Enabled ? "" : " disabled");
    }


    // ---- tabs, search, paging ----

    protected void Tab_Command(object sender, CommandEventArgs e)
    {
        ActiveTab = Convert.ToString(e.CommandArgument);
        PageNo = 1;

        LoadTransactionHistory();
    }

    protected void btnSearch_Click(object sender, EventArgs e)
    {
        SearchTextValue = txtSearch.Text.Trim();
        PageNo = 1;

        LoadTransactionHistory();
    }

    protected void btnClearSearch_Click(object sender, EventArgs e)
    {
        txtSearch.Text = "";
        SearchTextValue = "";
        PageNo = 1;

        LoadTransactionHistory();
    }

    protected void lnkPrev_Click(object sender, EventArgs e)
    {
        if (PageNo > 1)
            PageNo = PageNo - 1;

        BindGrid();
    }

    protected void lnkNext_Click(object sender, EventArgs e)
    {
        PageNo = PageNo + 1;

        BindGrid();
    }


    // ---- row display ----

    protected static string Enc(object value)
    {
        return HttpUtility.HtmlEncode(Convert.ToString(value));
    }

    // The income account an acknowledgement credits: the one linked to the
    // payment's "Payment For" (Member Support). Shown in the Acknowledge pop-up.
    protected string CreditAccountText(object dataItem)
    {
        var row = (DataRowView)dataItem;

        // the database list procedure not updated yet (SQL\member_online_payment.sql):
        // the page still works, but cannot show the credit account
        if (!row.Row.Table.Columns.Contains("CreditAccountID"))
            return "Database update needed: run member_online_payment.sql";

        string text = clsMemberOnlinePayment.AccountText(row["CreditAccountID"], row["CreditAccountTitle"]);

        return HttpUtility.HtmlAttributeEncode(
            text.Length > 0 ? text : "Not set: this Payment For has no income account");
    }

    // What the office decided on a payment, for the Acknowledged / Declined
    // tabs. An acknowledged payment links to the member's Donation History,
    // where its receipt (the voucher) is listed.
    protected string Decision(object dataItem)
    {
        var row = (DataRowView)dataItem;

        string status = Convert.ToString(row["Status"]);

        if (status == "Acknowledged")
        {
            string voucher = Convert.ToString(row["VoucherID"]);

            string link = string.IsNullOrEmpty(voucher)
                ? ""
                : "<div><a href='" + HttpUtility.HtmlAttributeEncode(
                      ResolveUrl("~/Admin/MemberFeeReceipt.aspx?id=" + Convert.ToString(row["MemberID"]))) +
                  "' title='Open the member&#39;s Donation History'>" +
                  "<i class='fa-solid fa-receipt me-1'></i>Voucher # " + Enc(voucher) + "</a></div>";

            return "<span class='txn-ok'>" + DateText(row["AcknowledgedOn"]) + "</span>" + link;
        }

        if (status == "Declined")
        {
            return "<span class='txn-bad'>" + DateText(row["DeclinedOn"]) + "</span>" +
                "<div class='txn-reason'>" + Enc(row["DeclineReason"]) + "</div>";
        }

        return "";
    }

    private static string DateText(object value)
    {
        return value == null || value == DBNull.Value
            ? ""
            : Convert.ToDateTime(value).ToString("dd-MMM-yyyy hh:mm tt");
    }


    // ---- acknowledge / decline (Waiting tab) ----

    protected void rptTransactions_ItemCommand(
        object source,
        RepeaterCommandEventArgs e)
    {
        if (e.CommandName == "Acknowledge")
            Acknowledge(e.CommandArgument.ToString());
        else if (e.CommandName == "Decline")
            Decline(e.CommandArgument.ToString());
    }

    // The database creates the receipt voucher, posts it to the ledger and marks
    // the payment Acknowledged (all or nothing). Then the member is emailed and
    // the office sees the receipt details in a pop-up.
    private void Acknowledge(string paymentId)
    {
        // what the payment is for - read from the database, not from the browser
        string paymentFor = "";
        var lookup = new clsMemberOnlinePayment();
        var found = new System.Data.DataSet();

        if (lookup.LoadPage("Waiting", paymentId, 1, 50, ref found) && found.Tables.Count > 0)
        {
            foreach (System.Data.DataRow r in found.Tables[0].Rows)
            {
                if (Convert.ToString(r["PaymentID"]) == paymentId)
                {
                    paymentFor = Convert.ToString(r["PaymentForName"]);
                    break;
                }
            }
        }

        // Dr = the Rv Account of that payment type (Setup > Member > Payment Type Accounts)
        string[] rv = RvAccountFor(paymentFor);

        if (rv == null || rv[0].Length == 0)
        {
            toastrError("\"" + paymentFor + "\" has no Rv Account (debit). Set it in Setup > Member > Payment Type Accounts, then acknowledge.");
            return;
        }

        string bankId = rv[0];

        // the database posts to the saved account, so save it first
        var setting = new clsOnlinePaymentSetting { CompanyID = CurrentCompanyId, DebitAccountID = bankId };

        if (!setting.Save(Session["UserId"]?.ToString()))
        {
            toastrError(string.IsNullOrEmpty(setting.ErrMessage) ? "The bank account could not be saved." : setting.ErrMessage);
            return;
        }

        _accountLoaded = false;
        string accountTitle = OnlinePaymentAccountTitle ?? bankId;

        var payment = new clsMemberOnlinePayment
        {
            PaymentID = paymentId
        };

        if (!payment.Acknowledge(Session["UserId"]?.ToString()))
        {
            toastrError(
                string.IsNullOrEmpty(payment.ErrMessage)
                    ? "Failed to acknowledge the payment."
                    : payment.ErrMessage
            );

            LoadTransactionHistory();

            return;
        }

        bool emailed = EmailMember(
            payment,
            "Transaction Acknowledged",
            "Your payment has been verified and acknowledged by the administration. A receipt has been issued for it.",
            "Acknowledged",
            "Thank you for your contribution. May Allah reward you.",
            null,
            payment.VoucherID);

        ShowAcknowledgedPopup(payment, accountTitle, emailed);

        LoadTransactionHistory();
    }

    // The receipt details, shown to the office after a payment is acknowledged
    private void ShowAcknowledgedPopup(clsMemberOnlinePayment payment, string accountTitle, bool emailed)
    {
        var memberObj = new clsmembers
        {
            CompanyID = payment.CompanyID,
            MemberID = payment.MemberID
        };

        string member = memberObj.LoadMemberMst()
            ? (memberObj.MemberName + " (" + memberObj.MemberShipNo + ")")
            : "Member ID " + payment.MemberID;

        var info = new Dictionary<string, string>
        {
            { "reference", payment.PaymentID },
            { "voucher", payment.VoucherID },
            { "member", member },
            { "paymentFor", payment.PaymentForName },
            { "amount", "Rs. " + Convert.ToDecimal(payment.AmountPaid, System.Globalization.CultureInfo.InvariantCulture).ToString("N2") },
            { "debitAccount", string.IsNullOrEmpty(payment.DebitAccountText) ? accountTitle : payment.DebitAccountText },
            { "creditAccount", payment.CreditAccountText },
            { "emailed", emailed ? "1" : "0" },
            { "historyUrl", ResolveUrl("~/Admin/MemberFeeReceipt.aspx?id=" + payment.MemberID) }
        };

        string json = new JavaScriptSerializer().Serialize(info).Replace("</", "<\\/");

        ScriptManager.RegisterStartupScript(
            this,
            GetType(),
            "acknowledged_" + Guid.NewGuid(),
            "showAcknowledged(" + json + ");",
            true
        );
    }

    // The payment is marked declined with the reason typed by the office (the
    // row is kept; the member sees the reason in My Payment History) and the
    // member is emailed.
    private void Decline(string paymentId)
    {
        string reason = (hdnDeclineReason.Value ?? "").Trim();

        hdnDeclineReason.Value = "";

        if (reason.Length == 0)
        {
            toastrError("Please enter the reason for declining.");
            return;
        }

        if (reason.Length > 500)
            reason = reason.Substring(0, 500);

        var payment = new clsMemberOnlinePayment
        {
            PaymentID = paymentId
        };

        if (!payment.Decline(Session["UserId"]?.ToString(), reason))
        {
            toastrError(
                string.IsNullOrEmpty(payment.ErrMessage)
                    ? "Failed to decline the payment."
                    : payment.ErrMessage
            );

            LoadTransactionHistory();

            return;
        }

        bool emailed = EmailMember(
            payment,
            "Transaction Declined",
            "Your submitted payment could not be confirmed by the administration. Please check the reason below and contact the office if needed.",
            "Declined",
            "If you have already paid, please send the correct receipt again from Pay Now.",
            reason,
            null);

        toastrSuccess(
            emailed
                ? "Payment declined. The member was emailed."
                : "Payment declined. The member could not be emailed.");

        LoadTransactionHistory();
    }

    // Emails the member of a decided payment. The decision is already saved, so
    // a failed email never undoes it: returns false when the member could not
    // be loaded or emailed.
    private bool EmailMember(
        clsMemberOnlinePayment payment,
        string subject,
        string message,
        string statusText,
        string footer,
        string reason,
        string voucherId)
    {
        try
        {
            var memberObj = new clsmembers
            {
                CompanyID = payment.CompanyID,
                MemberID = payment.MemberID
            };

            if (!memberObj.LoadMemberMst())
                return false;

            string emailId = memberObj.EmailID;

            if (string.IsNullOrWhiteSpace(emailId))
                return false;

            string smtpHost = ConfigurationManager.AppSettings["SMTP_Host"];
            int smtpPort = int.Parse(ConfigurationManager.AppSettings["SMTP_Port"]);
            string smtpUser = ConfigurationManager.AppSettings["SMTP_Username"];
            string smtpPass = ConfigurationManager.AppSettings["SMTP_Password"];
            string smtpFrom = ConfigurationManager.AppSettings["SMTP_From"];
            int maxRetries = int.Parse(ConfigurationManager.AppSettings["SMTP_MaxRetries"] ?? "3");
            bool ignoreCert = bool.Parse(ConfigurationManager.AppSettings["SMTP_IgnoreInvalidCert"] ?? "false");

            var rows = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("Reference #", payment.PaymentID),
                new KeyValuePair<string, string>("Membership #", memberObj.MemberShipNo ?? ""),
                new KeyValuePair<string, string>("Member name", memberObj.MemberName),
                new KeyValuePair<string, string>("Decided on", DateTime.Now.ToString("dd-MMM-yyyy HH:mm")),
                new KeyValuePair<string, string>("Status", statusText)
            };

            if (!string.IsNullOrEmpty(voucherId))
                rows.Add(new KeyValuePair<string, string>("Receipt voucher #", voucherId));

            if (!string.IsNullOrEmpty(reason))
                rows.Add(new KeyValuePair<string, string>("Reason", reason));

            string emailBody = clsEmailTemplate.Build(
                subject,
                memberObj.MemberName,
                message,
                rows,
                null, null,
                footer);

            clsSendImplicitSslEmail.SendEmail(
                smtpHost,
                smtpPort,
                smtpUser,
                smtpPass,
                smtpFrom,
                "KSVJ Transaction",
                emailId,
                "",
                subject,
                emailBody,
                null,
                null,
                maxRetries,
                ignoreCert,
                subject,
                payment.MemberID
            );

            return true;
        }
        catch
        {
            return false;
        }
    }


    private void toastrSuccess(string message)
    {
        string script =
            $"toastr.success('{System.Web.HttpUtility.JavaScriptStringEncode(message)}', 'Success');";

        ScriptManager.RegisterStartupScript(
            this,
            GetType(),
            "toastrSuccess_" + Guid.NewGuid(),
            script,
            true
        );
    }


    private void toastrError(string message)
    {
        string script =
            $"toastr.error('{System.Web.HttpUtility.JavaScriptStringEncode(message)}', 'Error');";

        ScriptManager.RegisterStartupScript(
            this,
            GetType(),
            "toastrError_" + Guid.NewGuid(),
            script,
            true
        );
    }
}
