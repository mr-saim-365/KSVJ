using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI.WebControls;

// Group Ledger: pick a group account; the ledger of every account under it (any depth) that has an opening balance or entries,
// one section per account with its closing balance, a total per account and a grand total; print / PDF / Excel.
// Page -> clsGroupLedger (account list) + KsvjReportBuilders.Ledger (the same ledger as Accounts Ledger, several accounts).
// Staff only: a member login is sent back to the dashboard.
public partial class Admin_GroupLedger : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private bool IsMember => !string.IsNullOrEmpty(Session["MemberId"]?.ToString()) && Session["MemberId"].ToString() != "0";

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsMember)
        {
            Response.Redirect("Dashboard.aspx");
            return;
        }

        if (IsPostBack)
            return;

        // fiscal years (the active one is selected)
        var fy = new clsFiscalYear { CompanyID = CurrentCompanyId };
        var ds = new DataSet();

        if (fy.LoadAllRecords(ref ds) && ds.Tables.Count > 0)
        {
            ddlFiscalYear.Items.Clear();
            ds.Tables[0].DefaultView.Sort = "StartDate DESC";

            foreach (DataRowView r in ds.Tables[0].DefaultView)
                ddlFiscalYear.Items.Add(new ListItem(Convert.ToString(r["YearName"]), Convert.ToString(r["FiscalYearId"])));

            string active = Session["ActiveFYID"]?.ToString();

            if (string.IsNullOrEmpty(active) || ddlFiscalYear.Items.FindByValue(active) == null)
            {
                foreach (DataRowView r in ds.Tables[0].DefaultView)
                    if (Convert.ToString(r["Active"]).Equals("True", StringComparison.OrdinalIgnoreCase))
                        active = Convert.ToString(r["FiscalYearId"]);
            }

            if (!string.IsNullOrEmpty(active) && ddlFiscalYear.Items.FindByValue(active) != null)
                ddlFiscalYear.SelectedValue = active;
        }

        // group accounts (the head accounts)
        var groups = new clsGroupLedger { CompanyId = CurrentCompanyId };
        ds = new DataSet();

        ddlGroup.Items.Clear();
        ddlGroup.Items.Add(new ListItem("All Accounts", "0"));

        if (groups.LoadGroups(ref ds) && ds.Tables.Count > 0)
        {
            foreach (DataRow r in ds.Tables[0].Rows)
            {
                string id = Convert.ToString(r["AccountID"]);
                int level = r["TotLevel"] == DBNull.Value ? 1 : Convert.ToInt32(r["TotLevel"]);
                string title = Convert.ToString(r["AccountTitle"]).Trim();

                // main accounts (1 Assets, 2 Liabilities ...) in capitals; every item is left aligned (no tree indent)
                if (level <= 1)
                    title = title.ToUpperInvariant();

                ddlGroup.Items.Add(new ListItem(id + " - " + title, id));
            }
        }

        SetDatesFromFiscalYear();

        // opened from the Chart of Account page (?acc=<id>, &print=1 prints it): choose the group and show the report
        string linkAcc = (Request.QueryString["acc"] ?? "").Trim();

        if (linkAcc.Length > 0 && ddlGroup.Items.FindByValue(linkAcc) != null)
        {
            ddlGroup.SelectedValue = linkAcc;
            btnShow_Click(btnShow, EventArgs.Empty);

            if (Request.QueryString["print"] == "1")
                ClientScript.RegisterStartupScript(GetType(), "autoprint", "setTimeout(function(){ window.print(); }, 500);", true);
        }
    }

    protected void ddlFiscalYear_SelectedIndexChanged(object sender, EventArgs e)
    {
        SetDatesFromFiscalYear();

        // the report below belongs to the old year: clear it, it is loaded again on Proceed
        litMsg.Text = "";
        litReport.Text = "";
        btnPrint.Visible = false;
    }

    // date boxes: the whole fiscal year (to today when the year is still running)
    private void SetDatesFromFiscalYear()
    {
        var fy = new clsFiscalYear { CompanyID = CurrentCompanyId };
        var ds = new DataSet();

        if (!fy.LoadAllRecords(ref ds) || ds.Tables.Count == 0)
            return;

        foreach (DataRow r in ds.Tables[0].Rows)
        {
            if (Convert.ToString(r["FiscalYearId"]) != ddlFiscalYear.SelectedValue)
                continue;

            DateTime from = Convert.ToDateTime(r["StartDate"]);
            DateTime to = Convert.ToDateTime(r["EndDate"]);

            if (to > DateTime.Today && from <= DateTime.Today)
                to = DateTime.Today;

            txtFrom.Text = from.ToString(modGeneral.SHORTDATEFORMATDISPLAY);
            txtTo.Text = to.ToString(modGeneral.SHORTDATEFORMATDISPLAY);
            return;
        }
    }

    // The ledger of the group for the filters on the page (null + message when there is nothing to show)
    // yearGroupId: build that main account (with yearGroupText as its name) for the whole chosen fiscal year (first to last day), whatever group and dates are on the screen
    private RkReport BuildReport(string yearGroupId = null, string yearGroupText = null)
    {
        bool wholeYear = yearGroupId != null;
        bool allAccounts = !wholeYear && ddlGroup.SelectedValue == "0";     // no group chosen: every main account, for the dates on the screen

        DateTime from, to;

        if (wholeYear)
        {
            if (!FiscalYearDates(out from, out to))
            {
                Message("warning", "The fiscal year was not found.");
                return null;
            }

            Server.ScriptTimeout = 900;     // about 0.3 s per account: the whole chart takes more than the default 110 s on a slow server
        }
        else if (!DateTime.TryParseExact(txtFrom.Text.Trim(), modGeneral.SHORTDATEFORMATDISPLAY, CultureInfo.InvariantCulture, DateTimeStyles.None, out from) ||
                 !DateTime.TryParseExact(txtTo.Text.Trim(), modGeneral.SHORTDATEFORMATDISPLAY, CultureInfo.InvariantCulture, DateTimeStyles.None, out to))
        {
            Message("warning", "Please enter both dates.");
            return null;
        }

        var groupIds = new List<string>();

        if (allAccounts)
        {
            Server.ScriptTimeout = 900;     // the whole chart is slow, as for the whole-year Excel

            var groups = new clsGroupLedger { CompanyId = CurrentCompanyId };
            var gds = new DataSet();

            if (!groups.LoadGroups(ref gds) || gds.Tables.Count == 0)
            {
                Message("danger", string.IsNullOrEmpty(groups.ErrMessage) ? "Unable to load the main accounts." : groups.ErrMessage);
                return null;
            }

            foreach (DataRow r in gds.Tables[0].Rows)
                if (Convert.ToInt32(r["TotLevel"] == DBNull.Value ? 1 : r["TotLevel"]) <= 1)
                    groupIds.Add(Convert.ToString(r["AccountID"]));     // the main accounts: the groups under them come with them
        }
        else
            groupIds.Add(yearGroupId ?? ddlGroup.SelectedValue);

        var ids = new List<string>();
        var texts = new List<string>();

        foreach (string groupId in groupIds)
        {
            var grp = new clsGroupLedger { CompanyId = CurrentCompanyId, GroupId = groupId, FiscalYearId = ddlFiscalYear.SelectedValue };
            var ds = new DataSet();

            if (!grp.LoadAccounts(ref ds) || ds.Tables.Count == 0)
            {
                Message("danger", string.IsNullOrEmpty(grp.ErrMessage) ? "Unable to load the accounts of the group." : grp.ErrMessage);
                return null;
            }

            foreach (DataRow r in ds.Tables[0].Rows)
            {
                ids.Add(Convert.ToString(r["AccountID"]));
                texts.Add(Convert.ToString(r["AccountID"]) + " - " + Convert.ToString(r["AccountTitle"]).Trim());     // the account id first
            }
        }

        if (ids.Count == 0)
        {
            Message("info", wholeYear || allAccounts ? "No account has an opening balance or a transaction." : "No account under this group has an opening balance or a transaction.");
            return null;
        }

        string message, kind;

        RkReport rep = KsvjReportBuilders.Ledger(CurrentCompanyId, Session["CountryId"]?.ToString(), ids, texts,
            ddlFiscalYear.SelectedValue, ddlFiscalYear.SelectedItem.Text,
            "0", "0", "",     // Hold = No, all voucher types
            from, to, out message, out kind);

        if (rep == null)
        {
            Message(kind, message);
            return null;
        }

        string groupText = wholeYear ? yearGroupText : allAccounts ? "All accounts" : ddlGroup.SelectedItem.Text.Replace("" + (char)160, "").Trim();

        rep.Title = "Group Ledger";
        rep.SheetName = "Group Ledger";
        rep.Lines.Insert(1, "Group: " + groupText);

        return rep;
    }

    protected void btnShow_Click(object sender, EventArgs e)
    {
        litMsg.Text = "";
        litReport.Text = "";
        btnPrint.Visible = false;

        RkReport rep = BuildReport();

        if (rep == null)
            return;

        litReport.Text = ReportKit.ToHtml(rep, true);
        btnPrint.Visible = true;
    }

    protected void btnPdf_Click(object sender, EventArgs e)
    {
        RkReport rep = BuildReport();

        if (rep == null)
            return;

        byte[] pdf;

        try
        {
            pdf = ReportKit.ToPdf(rep);
        }
        catch (Exception ex)
        {
            Message("danger", "Unable to create the PDF. " + ex.Message);
            return;
        }

        ReportKit.Send(Response, pdf, "application/pdf", FileName("pdf"));
    }

    // the first and the last day of the chosen fiscal year
    private bool FiscalYearDates(out DateTime from, out DateTime to)
    {
        from = to = DateTime.Today;
        var fy = new clsFiscalYear { CompanyID = CurrentCompanyId };
        var ds = new DataSet();

        if (!fy.LoadAllRecords(ref ds) || ds.Tables.Count == 0)
            return false;

        foreach (DataRow r in ds.Tables[0].Rows)
            if (Convert.ToString(r["FiscalYearId"]) == ddlFiscalYear.SelectedValue)
            {
                from = Convert.ToDateTime(r["StartDate"]);
                to = Convert.ToDateTime(r["EndDate"]);
                return true;
            }

        return false;
    }

    // one click: the ledger of every account for the whole fiscal year, as one Excel file with a sheet for each main account
    // (1 Assets, 2 Liabilities, 3 Capital, 4 Revenue, 6 Expenses ...): the accounts under it, a total per account and a grand total
    protected void btnYearExcel_Click(object sender, EventArgs e)
    {
        var groups = new clsGroupLedger { CompanyId = CurrentCompanyId };
        var ds = new DataSet();

        if (!groups.LoadGroups(ref ds) || ds.Tables.Count == 0)
        {
            Message("danger", string.IsNullOrEmpty(groups.ErrMessage) ? "Unable to load the main accounts." : groups.ErrMessage);
            return;
        }

        var sheets = new List<KeyValuePair<string, RkReport>>();

        foreach (DataRow r in ds.Tables[0].Rows)
        {
            if (Convert.ToInt32(r["TotLevel"] == DBNull.Value ? 1 : r["TotLevel"]) > 1)
                continue;     // the main accounts only; the groups under them are inside their sheet

            string id = Convert.ToString(r["AccountID"]);
            string title = Convert.ToString(r["AccountTitle"]).Trim();

            litMsg.Text = "";
            RkReport rep = BuildReport(id, id + " - " + title.ToUpperInvariant());

            if (rep != null)
                sheets.Add(new KeyValuePair<string, RkReport>(id + " " + title, rep));     // a main account with no entries gets no sheet
        }

        litMsg.Text = "";

        if (sheets.Count == 0)
        {
            Message("info", "No account has an opening balance or a transaction in this fiscal year.");
            return;
        }

        clsExcelExport.StreamReports(Context, sheets, "GroupLedger-FY" + Regex.Replace(ddlFiscalYear.SelectedItem.Text, "[^0-9A-Za-z-]", "") + ".xlsx");
    }

    protected void btnExcel_Click(object sender, EventArgs e)
    {
        RkReport rep = BuildReport();

        if (rep == null)
            return;

        clsExcelExport.StreamReport(Context, rep, FileName("xlsx"));
    }

    private string FileName(string ext)
    {
        string grp = ddlGroup.SelectedValue == "0" ? "All" : Regex.Replace(ddlGroup.SelectedValue ?? "", "[^0-9A-Za-z]", "");
        return "GroupLedger-" + grp + "-" + DateTime.Today.ToString("yyyyMMdd") + "." + ext;
    }

    private void Message(string kind, string text)
    {
        litMsg.Text = "<div class=\"alert alert-" + kind + " py-2\">" + HttpUtility.HtmlEncode(text) + "</div>";
    }
}
