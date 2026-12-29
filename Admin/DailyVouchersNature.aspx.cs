using System;
using System.Data;
using System.Globalization;
using System.Web;

// Daily Vouchers - Nature Wise: every voucher line of the chosen days grouped by day and by the nature of its account
// (Asset / Liability / Capital / Revenue / Expense), with a summary per day, print / PDF / Excel (Excel and PDF = the detail).
// Page -> DailyVouchersReport -> Account_Daily_Vouchers_Nature. Staff only.
public partial class Admin_DailyVouchersNature : System.Web.UI.Page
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

        // today (inside the working fiscal year) is the default day
        DateTime day = DateTime.Today, from, to;

        if (DateTime.TryParse(Convert.ToString(Session["FYDateFrom"]), CultureInfo.InvariantCulture, DateTimeStyles.None, out from) && day < from)
            day = from;
        if (DateTime.TryParse(Convert.ToString(Session["FYDateTo"]), CultureInfo.InvariantCulture, DateTimeStyles.None, out to) && day > to)
            day = to;

        txtFrom.Text = day.ToString(modGeneral.SHORTDATEFORMATDISPLAY);
        txtTo.Text = day.ToString(modGeneral.SHORTDATEFORMATDISPLAY);
    }

    // the data for the filters on the page (null + message when there is nothing to show)
    private DataTable LoadData(out DateTime from, out DateTime to, out string natureText, out bool postedOnly)
    {
        natureText = ddlNature.SelectedItem.Text;
        postedOnly = ddlStatus.SelectedValue == "1";
        from = to = DateTime.Today;

        if (!DateTime.TryParseExact(txtFrom.Text.Trim(), modGeneral.SHORTDATEFORMATDISPLAY, CultureInfo.InvariantCulture, DateTimeStyles.None, out from) ||
            !DateTime.TryParseExact(txtTo.Text.Trim(), modGeneral.SHORTDATEFORMATDISPLAY, CultureInfo.InvariantCulture, DateTimeStyles.None, out to))
        {
            Message("warning", "Please enter both dates as dd-MM-yyyy.");
            return null;
        }

        string message, kind;
        DataTable dt = DailyVouchersReport.Load(CurrentCompanyId, from, to, ddlNature.SelectedValue, postedOnly, out message, out kind);

        if (dt == null)
            Message(kind, message);

        return dt;
    }

    protected void btnShow_Click(object sender, EventArgs e)
    {
        litMsg.Text = "";
        litReport.Text = "";
        btnPrint.Visible = false;

        DateTime from, to;
        string natureText;
        bool postedOnly;
        DataTable dt = LoadData(out from, out to, out natureText, out postedOnly);

        if (dt == null)
            return;

        litReport.Text = "<div class=\"rk-section\">Summary</div>" + ReportKit.ToHtml(DailyVouchersReport.Summary(dt, from, to, natureText, postedOnly), true)
                       + "<div class=\"rk-section\">Detail</div>" + ReportKit.ToHtml(DailyVouchersReport.Detail(dt, from, to, natureText, postedOnly), true);
        btnPrint.Visible = true;
    }

    private RkReport DetailReport()
    {
        DateTime from, to;
        string natureText;
        bool postedOnly;
        DataTable dt = LoadData(out from, out to, out natureText, out postedOnly);

        return dt == null ? null : DailyVouchersReport.Detail(dt, from, to, natureText, postedOnly);
    }

    protected void btnPdf_Click(object sender, EventArgs e)
    {
        RkReport rep = DetailReport();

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

        ReportKit.Send(Response, pdf, "application/pdf", "DailyVouchersNature-" + DateTime.Today.ToString("yyyyMMdd") + ".pdf");
    }

    protected void btnExcel_Click(object sender, EventArgs e)
    {
        RkReport rep = DetailReport();

        if (rep == null)
            return;

        clsExcelExport.StreamReport(Context, rep, "DailyVouchersNature-" + DateTime.Today.ToString("yyyyMMdd") + ".xlsx");
    }

    private void Message(string kind, string text)
    {
        litMsg.Text = "<div class=\"alert alert-" + kind + " py-2\">" + HttpUtility.HtmlEncode(text) + "</div>";
    }
}
