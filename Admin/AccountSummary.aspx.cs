using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Web;
using System.Web.UI.WebControls;

// Account Summary: opening / debit / credit / balance of every account that moved, grouped by its parent group,
// with print / PDF / Excel. Page -> clsReports.rptAccountSummary -> rptAccountSummary.
// Staff only: a member login is sent back to the dashboard.
public partial class Admin_AccountSummary : System.Web.UI.Page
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

        // account groups (everything under the chosen group is listed; none chosen = all accounts)
        var acc = new clsAccountMaster { IsHeadAccount = "Y", CompanyId = CurrentCompanyId };
        ds = new DataSet();

        ddlAccount.Items.Clear();
        ddlAccount.Items.Add(new ListItem("All accounts", "0"));

        if (acc.LoadType(ref ds) && ds.Tables.Count > 0)
        {
            ds.Tables[0].DefaultView.Sort = "AccountID ASC";

            foreach (DataRowView r in ds.Tables[0].DefaultView)
            {
                string id = Convert.ToString(r["AccountID"]);
                int level = r["TotLevel"] == DBNull.Value ? 0 : Convert.ToInt32(r["TotLevel"]);

                // main groups and the groups under them are enough to choose from
                if (level >= 1 && level <= 4)
                    ddlAccount.Items.Add(new ListItem(new string('\u00A0', (level - 1) * 3) + id + " - " + Convert.ToString(r["AccountTitle"]), id));
            }
        }

        SetDatesFromFiscalYear();

        // opened from the Chart of Account page (?acc=<id>, &print=1 prints it): choose the account and show the report
        string linkAcc = (Request.QueryString["acc"] ?? "").Trim();

        if (linkAcc.Length > 0 && ddlAccount.Items.FindByValue(linkAcc) != null)
        {
            ddlAccount.SelectedValue = linkAcc;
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

    // The summary for the filters on the page (null + message when there is nothing to show)
    private RkReport BuildReport()
    {
        DateTime from, to;

        if (!DateTime.TryParseExact(txtFrom.Text, modGeneral.SHORTDATEFORMATDISPLAY, CultureInfo.InvariantCulture, DateTimeStyles.None, out from) ||
            !DateTime.TryParseExact(txtTo.Text, modGeneral.SHORTDATEFORMATDISPLAY, CultureInfo.InvariantCulture, DateTimeStyles.None, out to))
        {
            Message("warning", "Please enter both dates.");
            return null;
        }

        string message, kind;

        RkReport rep = KsvjReportBuilders.Summary(CurrentCompanyId, Session["CountryId"]?.ToString(),
            new[] { ddlAccount.SelectedValue }, new[] { ddlAccount.SelectedItem.Text },
            ddlFiscalYear.SelectedValue, ddlFiscalYear.SelectedItem.Text,
            from, to, out message, out kind, ddlOpeningMode.SelectedValue);

        if (rep == null)
            Message(kind, message);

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

        ReportKit.Send(Response, pdf, "application/pdf", "AccountSummary-" + DateTime.Today.ToString("yyyyMMdd") + ".pdf");
    }

    protected void btnExcel_Click(object sender, EventArgs e)
    {
        RkReport rep = BuildReport();

        if (rep == null)
            return;

        clsExcelExport.StreamReport(Context, rep, "AccountSummary-" + DateTime.Today.ToString("yyyyMMdd") + ".xlsx");
    }

    private void Message(string kind, string text)
    {
        litMsg.Text = "<div class=\"alert alert-" + kind + " py-2\">" + HttpUtility.HtmlEncode(text) + "</div>";
    }
}
