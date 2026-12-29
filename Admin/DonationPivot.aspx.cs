using System;
using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI.WebControls;

// Donation Pivot: donations received by nature of payment (rows: Monthly fee, then the other natures) and month (columns), for a
// period (the fiscal year by default, any dates can be typed), all members or one member (membership no, or ?mid=<member id> from
// the Donation History page). Screen, print, PDF and Excel.
// Page -> clsDonationPivot -> sp_Donation_Pivot (SQL/donation_pivot.sql). Staff only.
public partial class Admin_DonationPivot : System.Web.UI.Page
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

        SetDatesFromFiscalYear();

        // opened from the Donation History of a member: ?mid=<member id>
        string mid = (Request.QueryString["mid"] ?? "").Trim();
        int n;

        if (mid.Length > 0 && int.TryParse(mid, out n))
        {
            hfMemberId.Value = mid;
            btnShow_Click(btnShow, EventArgs.Empty);
        }
    }

    protected void ddlFiscalYear_SelectedIndexChanged(object sender, EventArgs e)
    {
        SetDatesFromFiscalYear();
        litMsg.Text = "";
        litReport.Text = "";
        btnPrint.Visible = false;
    }

    // date boxes: the whole fiscal year (first to last day)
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

            txtFrom.Text = Convert.ToDateTime(r["StartDate"]).ToString(modGeneral.SHORTDATEFORMATDISPLAY);
            txtTo.Text = Convert.ToDateTime(r["EndDate"]).ToString(modGeneral.SHORTDATEFORMATDISPLAY);
            return;
        }
    }

    // The report for the filters on the page (null + message when there is nothing to show)
    private RkReport BuildReport()
    {
        DateTime from, to;

        if (!DateTime.TryParseExact(txtFrom.Text, modGeneral.SHORTDATEFORMATDISPLAY, CultureInfo.InvariantCulture, DateTimeStyles.None, out from) ||
            !DateTime.TryParseExact(txtTo.Text, modGeneral.SHORTDATEFORMATDISPLAY, CultureInfo.InvariantCulture, DateTimeStyles.None, out to))
        {
            Message("warning", "Please enter both dates.");
            return null;
        }

        if (from > to)
        {
            Message("warning", "Date From is after Date To.");
            return null;
        }

        if (clsDonationPivot.Months(from, to).Count > clsDonationPivot.MaxMonths)
        {
            Message("warning", "The period is longer than " + clsDonationPivot.MaxMonths + " months: choose a shorter period.");
            return null;
        }

        // a membership no typed on the page wins over the member from the Donation History link
        string no = txtMembershipNo.Text.Trim();

        if (no.Length > 0)
            hfMemberId.Value = "";

        var obj = new clsDonationPivot { CompanyId = CurrentCompanyId, MemberId = hfMemberId.Value, MemberShipNo = no };
        var ds = new DataSet();

        if (!obj.Load(from, to, ref ds) || ds.Tables.Count == 0)
        {
            Message("danger", string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to load the donations." : obj.ErrMessage);
            return null;
        }

        string memberLine = "";
        litMember.Text = "";

        if (ds.Tables.Count > 1 && ds.Tables[1].Rows.Count > 0)
        {
            DataRow m = ds.Tables[1].Rows[0];
            memberLine = Convert.ToString(m["MemberShipNo"]) + " - " + Convert.ToString(m["MemberName"]);
            hfMemberId.Value = Convert.ToString(m["memberId"]);
            litMember.Text = "<span class=\"badge text-bg-info\" style=\"font-size:13px;\">" + HttpUtility.HtmlEncode(memberLine) + "</span>";
        }

        if (ds.Tables[0].Rows.Count == 0)
        {
            Message("info", "No donation was received in this period" + (memberLine.Length > 0 ? " from this member." : "."));
            return null;
        }

        return clsDonationPivot.BuildReport(ds, from, to, memberLine);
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

    protected void btnExcel_Click(object sender, EventArgs e)
    {
        RkReport rep = BuildReport();

        if (rep == null)
            return;

        clsExcelExport.StreamReport(Context, rep, FileName("xlsx"));
    }

    private string FileName(string ext)
    {
        return "DonationPivot-" + Regex.Replace(txtFrom.Text + "-" + txtTo.Text, "[^0-9A-Za-z-]", "") + "." + ext;
    }

    private void Message(string kind, string text)
    {
        litMsg.Text = "<div class=\"alert alert-" + kind + " py-2\">" + HttpUtility.HtmlEncode(text) + "</div>";
    }
}
