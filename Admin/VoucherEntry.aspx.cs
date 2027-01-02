using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.UI.WebControls;

// Voucher entry: Payment (PV), Receipt (RV) and Journal (JV). One page for the three types.
//   ?id=add&ty=PV|RV|JV       a new voucher            ?id=<no>   open a saved voucher (change it while it is not posted)
//   &copy=<no>                start a new voucher from an existing one
// Posted vouchers and vouchers of a closed fiscal year are shown read-only. Page -> clsVoucherEntry -> Account_Voucher_* procedures.
public partial class Admin_VoucherEntry : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private bool IsMember => !string.IsNullOrEmpty(Session["MemberId"]?.ToString()) && Session["MemberId"].ToString() != "0";

    private clsVoucherEntry NewService()
    {
        return new clsVoucherEntry
        {
            CompanyId = CurrentCompanyId,
            UserId = Convert.ToString(Session["UserId"]),
            CountryId = Convert.ToString(Session["CountryId"]),
            RoleId = Convert.ToString(Session["RoleId"])
        };
    }

    private string SavedId => hdnId.Value;
    private bool IsSaved => !string.IsNullOrEmpty(hdnId.Value);

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsMember)
        {
            Response.Redirect("Dashboard.aspx");
            return;
        }

        // the account list is needed on every request (the page builds the line drop-down from it)
        DataTable accounts = LoadAccounts();

        if (IsPostBack)
            return;

        string id = (Request.QueryString["id"] ?? "").Trim();
        string copy = (Request.QueryString["copy"] ?? "").Trim();
        string type = (Request.QueryString["ty"] ?? "PV").Trim().ToUpper();

        if (type != "PV" && type != "RV" && type != "JV")
            type = "PV";

        FillBankList(accounts);

        if (id != "" && id.ToLower() != "add")
        {
            if (!ShowVoucher(id, false))
                return;
        }
        else if (copy != "")
        {
            if (WorkingYearClosed()) return;
            if (!ShowVoucher(copy, true))
                return;
        }
        else
        {
            if (WorkingYearClosed()) return;
            SetupNew(type);
        }

        ShowQueryStringMessage();
        ApplyMode();
    }

    // a new voucher cannot be started while the working fiscal year is closed (view only)
    private bool WorkingYearClosed()
    {
        if (FiscalYearSession.IsOpen(CurrentCompanyId, Convert.ToString(Session["ActiveFYID"])))
            return false;

        Response.Redirect("VouchersList.aspx?keep=1");
        return true;
    }

    // ---------------------------------------------------------------
    // Loading
    // ---------------------------------------------------------------

    private DataTable LoadAccounts()
    {
        var ds = new DataSet();

        if (!NewService().LoadAccounts(ref ds) || ds.Tables.Count == 0)
        {
            litAccounts.Text = "";
            return new DataTable();
        }

        var sb = new System.Text.StringBuilder();

        foreach (DataRow r in ds.Tables[0].Rows)
            sb.Append("<option value=\"").Append(HttpUtility.HtmlAttributeEncode(Convert.ToString(r["AccountID"]))).Append("\">")
              .Append(HttpUtility.HtmlEncode(Convert.ToString(r["AccountTitle"]))).Append("</option>");

        litAccounts.Text = sb.ToString();
        return ds.Tables[0];
    }

    private void FillBankList(DataTable accounts)
    {
        ddlBank.Items.Clear();
        ddlBank.Items.Add(new ListItem("", ""));

        foreach (DataRow r in accounts.Rows)
            if (Convert.ToString(r["IsCashBank"]) == "1")
                ddlBank.Items.Add(new ListItem(Convert.ToString(r["AccountID"]) + " - " + Convert.ToString(r["AccountTitle"]), Convert.ToString(r["AccountID"])));
    }

    // a new voucher: the date is today, kept inside the working fiscal year
    private void SetupNew(string type)
    {
        hdnId.Value = "";
        hdnType.Value = type;
        hdnReadOnly.Value = "0";
        hdnLines.Value = "[]";

        DateTime today = DateTime.Today, from, to;

        if (DateTime.TryParse(Convert.ToString(Session["FYDateFrom"]), CultureInfo.InvariantCulture, DateTimeStyles.None, out from) && today < from)
            today = from;
        if (DateTime.TryParse(Convert.ToString(Session["FYDateTo"]), CultureInfo.InvariantCulture, DateTimeStyles.None, out to) && today > to)
            today = to;

        txtDate.Text = today.ToString(modGeneral.SHORTDATEFORMATDISPLAY);
        ddlMode.SelectedValue = "Cash";
    }

    // opens a saved voucher; asCopy = use it as the start of a new one
    private bool ShowVoucher(string id, bool asCopy)
    {
        var ds = new DataSet();

        if (!NewService().LoadVoucher(id, ref ds) || ds.Tables.Count < 2 || ds.Tables[0].Rows.Count == 0)
        {
            Response.Redirect("VouchersList.aspx?keep=1");
            return false;
        }

        DataRow h = ds.Tables[0].Rows[0];
        string type = Convert.ToString(h["VoucherType"]);

        if (type != "PV" && type != "RV" && type != "JV")
        {
            litMsg.Text = Alert("warning", "Vouchers of type " + HttpUtility.HtmlEncode(type) + " cannot be opened on this page.");
            hdnType.Value = "JV";
            hdnReadOnly.Value = "1";
            hdnLines.Value = "[]";
            ApplyMode();
            return false;
        }

        hdnType.Value = type;
        hdnId.Value = asCopy ? "" : id;
        txtNarration.Text = Convert.ToString(h["Narration"]);
        txtRef.Text = Convert.ToString(h["Reference"]);

        string bank = Convert.ToString(h["BankAccountId"]);
        if (ddlBank.Items.FindByValue(bank) != null)
            ddlBank.SelectedValue = bank;

        string mode = Convert.ToString(h["PayMode"]);
        if (ddlMode.Items.FindByValue(mode) != null)
            ddlMode.SelectedValue = mode;

        bool posted = Convert.ToString(h["IsPost"]) == "True";
        bool open = Convert.ToString(h["FiscalYearOpen"]) == "True";

        if (asCopy)
        {
            DateTime today = DateTime.Today, from, to;
            if (DateTime.TryParse(Convert.ToString(Session["FYDateFrom"]), CultureInfo.InvariantCulture, DateTimeStyles.None, out from) && today < from) today = from;
            if (DateTime.TryParse(Convert.ToString(Session["FYDateTo"]), CultureInfo.InvariantCulture, DateTimeStyles.None, out to) && today > to) today = to;
            txtDate.Text = today.ToString(modGeneral.SHORTDATEFORMATDISPLAY);
            hdnReadOnly.Value = "0";
        }
        else
        {
            txtDate.Text = Convert.ToDateTime(h["VoucherDate"]).ToString(modGeneral.SHORTDATEFORMATDISPLAY);
            hdnReadOnly.Value = (posted || !open) ? "1" : "0";
            ViewState["Posted"] = posted;
            ViewState["Open"] = open;
        }

        var lines = new List<Dictionary<string, object>>();

        foreach (DataRow r in ds.Tables[1].Rows)
        {
            lines.Add(new Dictionary<string, object>
            {
                { "account", Convert.ToString(r["AccountId"]) },
                { "title", Convert.ToString(r["AccountTitle"]) },
                { "narration", Convert.ToString(r["Narration"]) },
                { "chequeNo", Convert.ToString(r["ChequeNo"]) },
                { "chequeDate", r["ChequeDate"] == DBNull.Value || Convert.ToDateTime(r["ChequeDate"]).Year <= 1900 ? "" : Convert.ToDateTime(r["ChequeDate"]).ToString(modGeneral.SHORTDATEFORMATDISPLAY) },     // 01-Jan-1900 = no cheque date
                { "debit", Convert.ToDecimal(r["Debit"]) },
                { "credit", Convert.ToDecimal(r["Credit"]) }
            });
        }

        hdnLines.Value = new JavaScriptSerializer().Serialize(lines);
        return true;
    }

    private void ShowQueryStringMessage()
    {
        switch (Request.QueryString["m"])
        {
            case "s": litMsg.Text = Alert("success", "Voucher saved."); break;
            case "loan": litMsg.Text = Alert("warning", "<b>Voucher saved, but please check it.</b> It uses the account of a loan. Loan payments and recoveries entered on " +
                "<b>Loan Register, Payment / Recovery</b> make their voucher automatically. If this amount is entered there too, it is counted twice: remove this voucher."); break;
            case "un": litMsg.Text = Alert("success", "Voucher unposted. It can be changed now."); break;
        }
    }

    // ---------------------------------------------------------------
    // Screen state: title, buttons, read-only
    // ---------------------------------------------------------------

    private void ApplyMode()
    {
        string type = hdnType.Value;
        bool posted = ViewState["Posted"] != null && (bool)ViewState["Posted"];
        bool open = ViewState["Open"] == null || (bool)ViewState["Open"];
        bool ro = hdnReadOnly.Value == "1";
        bool saved = IsSaved;

        string name = type == "PV" ? "Payment Voucher" : type == "RV" ? "Receipt Voucher" : "Journal Voucher";
        litTitle.Text = HttpUtility.HtmlEncode(name) + (saved ? " #" + HttpUtility.HtmlEncode(SavedId) : " (new)");
        litNo.Text = saved ? HttpUtility.HtmlEncode(SavedId) : "-";
        litBankLabel.Text = type == "PV" ? "Paid from (cash / bank)" : "Received in (cash / bank)";

        litBadge.Text = !saved ? "" :
            posted ? " <span class=\"ve-badge posted\">Posted</span>" :
            !open ? " <span class=\"ve-badge closed\">Closed year</span>" :
            " <span class=\"ve-badge draft\">Not posted</span>";

        divBank.Visible = type != "JV";
        divMode.Visible = type != "JV";

        btnSave.Visible = !ro;
        btnSavePost.Visible = !ro;
        btnPost.Visible = saved && !posted && open;
        btnUnpost.Visible = saved && posted && open && Convert.ToString(Session["RoleId"]) == "1";
        btnDelete.Visible = saved && !posted && open;

        // the printed voucher (Admin/VoucherPrint.ashx): page with the print dialog, and a PDF
        lnkPrint.Visible = saved;
        lnkPdf.Visible = saved;
        if (saved)
        {
            lnkPrint.HRef = "VoucherPrint.ashx?id=" + HttpUtility.UrlEncode(SavedId) + "&print=1";
            lnkPdf.HRef = "VoucherPrint.ashx?id=" + HttpUtility.UrlEncode(SavedId) + "&pdf=1";
        }

        // cheques of a payment from a bank account (Admin/ChequePrint.aspx; it says what is missing, for example "post it first")
        lnkCheque.Visible = saved && type == "PV" && ddlBank.SelectedValue.StartsWith("1307");
        lnkCheque.HRef = "ChequePrint.aspx?id=" + HttpUtility.UrlEncode(SavedId);

        txtDate.ReadOnly = ro;
        txtRef.ReadOnly = ro;
        txtNarration.ReadOnly = ro;
        ddlBank.Enabled = !ro;
        ddlMode.Enabled = !ro;

        if (ro)
            txtDate.CssClass = "form-control";
    }

    // ---------------------------------------------------------------
    // Buttons
    // ---------------------------------------------------------------

    protected void btnSave_Click(object sender, EventArgs e)
    {
        SaveVoucher(false);
    }

    protected void btnSavePost_Click(object sender, EventArgs e)
    {
        SaveVoucher(true);
    }

    private void SaveVoucher(bool post)
    {
        var svc = NewService();
        string type = hdnType.Value;

        if (!svc.Save(hdnId.Value, type, txtDate.Text.Trim(), type == "JV" ? "" : ddlBank.SelectedValue,
                      type == "JV" ? "" : ddlMode.SelectedValue, txtNarration.Text.Trim(), txtRef.Text.Trim(), DatabaseLines(hdnLines.Value), post))
        {
            litMsg.Text = Alert("danger", HttpUtility.HtmlEncode(svc.ResultMessage));
            RestoreModeAfterPostback();
            return;
        }

        // saved, but a loan account gets its vouchers from the loan page: show the voucher with a warning
        if (svc.LoanAccountUsed(txtDate.Text.Trim(), hdnLines.Value).Length > 0)
            Response.Redirect("VoucherEntry.aspx?id=" + HttpUtility.UrlEncode(svc.SavedVoucherId) + "&m=loan");
        else if (post)
            Response.Redirect("VouchersList.aspx?m=p&keep=1");
        else
            Response.Redirect("VoucherEntry.aspx?id=" + HttpUtility.UrlEncode(svc.SavedVoucherId) + "&m=s");
    }

    protected void btnPost_Click(object sender, EventArgs e)
    {
        var svc = NewService();

        if (!svc.Post(hdnId.Value))
        {
            litMsg.Text = Alert("danger", HttpUtility.HtmlEncode(svc.ResultMessage));
            RestoreModeAfterPostback();
            return;
        }

        Response.Redirect("VouchersList.aspx?m=p&keep=1");
    }

    protected void btnUnpost_Click(object sender, EventArgs e)
    {
        var svc = NewService();

        if (!svc.Unpost(hdnId.Value))
        {
            litMsg.Text = Alert("danger", HttpUtility.HtmlEncode(svc.ResultMessage));
            RestoreModeAfterPostback();
            return;
        }

        Response.Redirect("VoucherEntry.aspx?id=" + HttpUtility.UrlEncode(hdnId.Value) + "&m=un");
    }

    protected void btnDelete_Click(object sender, EventArgs e)
    {
        var svc = NewService();

        if (!svc.Delete(hdnId.Value))
        {
            litMsg.Text = Alert("danger", HttpUtility.HtmlEncode(svc.ResultMessage));
            RestoreModeAfterPostback();
            return;
        }

        Response.Redirect("VouchersList.aspx?m=d&keep=1");
    }

    // after a failed button the page is shown again as it was
    private void RestoreModeAfterPostback()
    {
        ApplyMode();
    }

    // ---------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------

    // the lines as the database wants them: cheque dates as yyyy-MM-dd
    private static string DatabaseLines(string json)
    {
        var ser = new JavaScriptSerializer();
        var list = ser.Deserialize<List<Dictionary<string, object>>>(string.IsNullOrWhiteSpace(json) ? "[]" : json);

        foreach (var l in list)
        {
            DateTime d;
            string cd = l.ContainsKey("chequeDate") ? Convert.ToString(l["chequeDate"]) : "";

            l["chequeDate"] = DateTime.TryParseExact(cd, modGeneral.SHORTDATEFORMATDISPLAY, CultureInfo.InvariantCulture, DateTimeStyles.None, out d)
                ? d.ToString(modGeneral.SQLSHORTDATEFORMAT) : "";
        }

        return ser.Serialize(list);
    }

    private static string Alert(string kind, string html)
    {
        return "<div class=\"alert alert-" + kind + " py-2 no-print\">" + html + "</div>";
    }
}
