using System;
using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI.WebControls;

// Loan Reports (Reports menu): the sheets of Loan.xlsx as reports - Loan Issued and Loan Received (borrower x month for a
// period: a fiscal year, all years, or any dates), Final Loan Position (as at a date, sub-total per category), Guarantors,
// and the Borrower Loan Detail (?r=detail&lid=<loan> from the Loan Register). Screen, print, PDF and Excel (clsExcelExport).
// Page -> clsLoanRegister -> sp_Loan_Register_List / sp_Loan_Report_Monthly (SQL/loan_register.sql); clsLoanReports builds them.
public partial class Admin_LoanReports : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private bool IsMember => !string.IsNullOrEmpty(Session["MemberId"]?.ToString()) && Session["MemberId"].ToString() != "0";
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    // "All years": from the first fiscal year of Loan.xlsx (July 2021)
    private static readonly DateTime AllFrom = new DateTime(2021, 7, 1);

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsMember)
        {
            Response.Redirect("Dashboard.aspx");
            return;
        }

        if (IsPostBack)
            return;

        ddlCategory.Items.Add(new ListItem("All", ""));
        foreach (string c in clsLoanRegister.Categories)
            ddlCategory.Items.Add(new ListItem(c, c));

        BindFiscalYears();
        BindLoans();
        SetDatesFromFiscalYear();

        // from the Loan Register: ?r=detail&lid=<loan>
        string r = (Request.QueryString["r"] ?? "").Trim();
        string lid = (Request.QueryString["lid"] ?? "").Trim();

        if (ddlReport.Items.FindByValue(r) != null)
            ddlReport.SelectedValue = r;

        if (lid.Length > 0 && ddlLoan.Items.FindByValue(lid) != null)
            ddlLoan.SelectedValue = lid;

        ApplyReport();
        ShowSelected();
    }

    private void BindFiscalYears()
    {
        var fy = new clsFiscalYear { CompanyID = CurrentCompanyId };
        var ds = new DataSet();

        ddlFiscalYear.Items.Clear();

        if (fy.LoadAllRecords(ref ds) && ds.Tables.Count > 0)
        {
            ds.Tables[0].DefaultView.Sort = "StartDate DESC";

            foreach (DataRowView r in ds.Tables[0].DefaultView)
                ddlFiscalYear.Items.Add(new ListItem(Convert.ToString(r["YearName"]), Convert.ToString(r["FiscalYearId"])));

            string active = Session["ActiveFYID"]?.ToString();

            if (string.IsNullOrEmpty(active) || ddlFiscalYear.Items.FindByValue(active) == null)
                foreach (DataRowView r in ds.Tables[0].DefaultView)
                    if (Convert.ToString(r["Active"]).Equals("True", StringComparison.OrdinalIgnoreCase))
                        active = Convert.ToString(r["FiscalYearId"]);

            if (!string.IsNullOrEmpty(active) && ddlFiscalYear.Items.FindByValue(active) != null)
                ddlFiscalYear.SelectedValue = active;
        }

        ddlFiscalYear.Items.Insert(0, new ListItem("All years (Jul-2021 to date)", "all"));
    }

    // the borrowers of the detail report: "S # - name (category)"
    private void BindLoans()
    {
        var obj = new clsLoanRegister { CompanyID = CurrentCompanyId };
        var ds = new DataSet();

        ddlLoan.Items.Clear();
        ddlLoan.Items.Add(new ListItem("Select Borrower", ""));

        if (!obj.List(ref ds) || ds.Tables.Count == 0)
            return;

        DataView v = ds.Tables[0].DefaultView;
        v.Sort = "Borrower ASC";

        foreach (DataRowView r in v)
        {
            string serial = r["LoanSerialNo"] == DBNull.Value ? "" : Convert.ToString(r["LoanSerialNo"]) + " - ";
            string member = Convert.ToString(r["MemberShipNo"]);
            ddlLoan.Items.Add(new ListItem(serial + r["Borrower"] + " (" + r["LoanCategory"] + (member.Length > 0 ? ", " + member : "") + ")",
                                           Convert.ToString(r["LoanApprovalID"])));
        }
    }

    protected void tab_Click(object sender, EventArgs e)
    {
        ddlReport.SelectedValue = ((LinkButton)sender).CommandArgument;
        ApplyReport();
        ShowSelected();
    }

    protected void ddlFiscalYear_SelectedIndexChanged(object sender, EventArgs e)
    {
        SetDatesFromFiscalYear();
        ShowSelected();
    }

    protected void filter_Changed(object sender, EventArgs e)
    {
        ShowSelected();
    }

    // shows the report of the selected tab; Borrower Detail waits until a borrower is chosen
    private void ShowSelected()
    {
        if (ddlReport.SelectedValue == "detail" && ddlLoan.SelectedValue == "")
        {
            ClearOutput();
            Message("info", "Choose the borrower.");
            return;
        }

        btnShow_Click(btnShow, EventArgs.Empty);
    }
    // the filters each report uses
    private void ApplyReport()
    {
        string r = ddlReport.SelectedValue;
        bool monthly = r == "issued" || r == "received";

        foreach (LinkButton tab in new[] { tabIssued, tabReceived, tabPosition, tabGuarantors, tabDetail })
            tab.CssClass = tab.CommandArgument == r ? "nav-link active fw-semibold" : "nav-link";

        phPeriod.Visible = monthly;
        phTo.Visible = monthly || r == "position";
        phFilters.Visible = r != "detail";
        phBorrower.Visible = r == "detail";
        litToLabel.Text = r == "position" ? "As at (empty = today)" : "Date To";

        if (r == "position" && !monthly)
            txtTo.Text = "";
        else if (monthly && txtTo.Text == "")
            SetDatesFromFiscalYear();
    }

    private void SetDatesFromFiscalYear()
    {
        DateTime from, to;

        if (!FiscalYearPeriod(out from, out to))
            return;

        txtFrom.Text = from.ToString("yyyy-MM-dd", Inv);
        txtTo.Text = to.ToString("yyyy-MM-dd", Inv);
    }

    // the dates of the fiscal year chosen ("All years": July 2021 to the end of the current fiscal year)
    private bool FiscalYearPeriod(out DateTime from, out DateTime to)
    {
        from = to = DateTime.MinValue;

        if (ddlFiscalYear.SelectedValue == "all")
        {
            DateTime t = DateTime.Today;
            from = AllFrom;
            to = new DateTime(t.Month >= 7 ? t.Year + 1 : t.Year, 6, 30);
            return true;
        }

        var fy = new clsFiscalYear { CompanyID = CurrentCompanyId };
        var ds = new DataSet();

        if (!fy.LoadAllRecords(ref ds) || ds.Tables.Count == 0)
            return false;

        foreach (DataRow r in ds.Tables[0].Rows)
        {
            if (Convert.ToString(r["FiscalYearId"]) != ddlFiscalYear.SelectedValue)
                continue;

            from = Convert.ToDateTime(r["StartDate"]);
            to = Convert.ToDateTime(r["EndDate"]);
            return true;
        }

        return false;
    }

    private void ClearOutput()
    {
        litMsg.Text = "";
        litReport.Text = "";
        btnPrint.Visible = false;
    }

    // The report for the filters on the page (null + message when there is nothing to show)
    private RkReport BuildReport()
    {
        string r = ddlReport.SelectedValue;
        string category = ddlCategory.SelectedValue, status = ddlStatus.SelectedValue;

        if (r == "detail")
            return BuildDetail();

        DateTime from = DateTime.MinValue, to = DateTime.MinValue;
        string asAt = "";

        if (r == "issued" || r == "received")
        {
            if (!DateTime.TryParseExact(txtFrom.Text, "yyyy-MM-dd", Inv, DateTimeStyles.None, out from) ||
                !DateTime.TryParseExact(txtTo.Text, "yyyy-MM-dd", Inv, DateTimeStyles.None, out to))
            {
                Message("warning", "Please enter both dates.");
                return null;
            }

            if (from > to)
            {
                Message("warning", "Date From is after Date To.");
                return null;
            }

            if (clsLoanReports.Months(from, to).Count > clsLoanReports.MaxMonths)
            {
                Message("warning", "The period is longer than " + clsLoanReports.MaxMonths + " months: choose a shorter period.");
                return null;
            }
        }
        else if (r == "position" && txtTo.Text.Trim().Length > 0)
        {
            DateTime d;
            if (!DateTime.TryParseExact(txtTo.Text, "yyyy-MM-dd", Inv, DateTimeStyles.None, out d))
            {
                Message("warning", "The As at date is not valid.");
                return null;
            }
            asAt = d.ToString("yyyy-MM-dd", Inv);
        }

        var obj = new clsLoanRegister { CompanyID = CurrentCompanyId, Category = category, Status = status, AsAt = asAt };
        var ds = new DataSet();

        if (!obj.List(ref ds) || ds.Tables.Count == 0)
        {
            Message("danger", string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to load the loans." : obj.ErrMessage);
            return null;
        }

        DataTable loans = ds.Tables[0];

        if (loans.Rows.Count == 0)
        {
            Message("info", "No loan matches these filters.");
            return null;
        }

        if (r == "position")
            return clsLoanReports.BuildPosition(loans, asAt, category, status);

        if (r == "guarantors")
            return clsLoanReports.BuildGuarantors(loans, category, status);

        var monthly = new DataSet();

        if (!obj.Monthly(from, to, ref monthly) || monthly.Tables.Count == 0)
        {
            Message("danger", string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to load the monthly amounts." : obj.ErrMessage);
            return null;
        }

        RkReport rep = clsLoanReports.BuildMonthly(loans, monthly.Tables[0], from, to, r == "received", category, status);

        if (rep.Rows.Count <= 1)
        {
            Message("info", "No loan was outstanding or paid / received in this period.");
            return null;
        }

        return rep;
    }

    private RkReport BuildDetail()
    {
        if (ddlLoan.SelectedValue == "")
        {
            Message("warning", "Choose the borrower.");
            return null;
        }

        var obj = new clsLoanRegister { CompanyID = CurrentCompanyId, LoanApprovalID = ddlLoan.SelectedValue };
        var ds = new DataSet();

        if (!obj.List(ref ds) || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            Message("danger", string.IsNullOrEmpty(obj.ErrMessage) ? "Loan not found." : obj.ErrMessage);
            return null;
        }

        var monthly = new DataSet();

        if (!obj.Monthly(new DateTime(1900, 1, 1), new DateTime(2100, 12, 31), ref monthly) || monthly.Tables.Count == 0)
        {
            Message("danger", string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to load the payments." : obj.ErrMessage);
            return null;
        }

        return clsLoanReports.BuildDetail(ds.Tables[0].Rows[0], monthly.Tables[0]);
    }

    protected void btnShow_Click(object sender, EventArgs e)
    {
        ClearOutput();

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

    // every sheet of Loan.xlsx in one workbook: the period of the monthly reports (their dates, or the fiscal year chosen when
    // another report is selected), Final Loan Position as at the end of that period, the category / status filters
    protected void btnExcelAll_Click(object sender, EventArgs e)
    {
        ClearOutput();

        string r = ddlReport.SelectedValue, category = ddlCategory.SelectedValue, status = ddlStatus.SelectedValue;
        DateTime from, to;

        if (r == "issued" || r == "received")
        {
            if (!DateTime.TryParseExact(txtFrom.Text, "yyyy-MM-dd", Inv, DateTimeStyles.None, out from) ||
                !DateTime.TryParseExact(txtTo.Text, "yyyy-MM-dd", Inv, DateTimeStyles.None, out to))
            {
                Message("warning", "Please enter both dates.");
                return;
            }
        }
        else if (!FiscalYearPeriod(out from, out to))
        {
            Message("warning", "Choose the fiscal year first.");
            return;
        }

        if (from > to)
        {
            Message("warning", "Date From is after Date To.");
            return;
        }

        if (clsLoanReports.Months(from, to).Count > clsLoanReports.MaxMonths)
        {
            Message("warning", "The period is longer than " + clsLoanReports.MaxMonths + " months: choose a shorter period.");
            return;
        }

        // position as at the end of the period; a period that is not over yet = today
        string asAt = to < DateTime.Today ? to.ToString("yyyy-MM-dd", Inv) : "";

        // the loans as the single reports read them: as at today, and (Final Loan Position) as at the end of the period
        var obj = new clsLoanRegister { CompanyID = CurrentCompanyId, Category = category, Status = status, AsAt = "" };
        var ds = new DataSet();
        var dsPos = new DataSet();

        if (!obj.List(ref ds) || ds.Tables.Count == 0)
        {
            Message("danger", string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to load the loans." : obj.ErrMessage);
            return;
        }

        if (asAt == "")
            dsPos = ds;
        else
        {
            var objPos = new clsLoanRegister { CompanyID = CurrentCompanyId, Category = category, Status = status, AsAt = asAt };
            if (!objPos.List(ref dsPos) || dsPos.Tables.Count == 0)
            {
                Message("danger", string.IsNullOrEmpty(objPos.ErrMessage) ? "Unable to load the loans." : objPos.ErrMessage);
                return;
            }
        }

        if (ds.Tables[0].Rows.Count == 0)
        {
            Message("info", "No loan matches these filters.");
            return;
        }

        var period = new DataSet();
        var all = new DataSet();

        if (!obj.Monthly(from, to, ref period) || period.Tables.Count == 0 ||
            !obj.Monthly(new DateTime(1900, 1, 1), new DateTime(2100, 12, 31), ref all) || all.Tables.Count == 0)
        {
            Message("danger", string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to load the monthly amounts." : obj.ErrMessage);
            return;
        }

        var sheets = clsLoanReports.BuildAllSheets(ds.Tables[0], dsPos.Tables[0], period.Tables[0], all.Tables[0], from, to, asAt, category, status);

        clsExcelExport.StreamReports(Context, sheets, "LoanReports-AllSheets-" + from.ToString("yyyyMMdd", Inv) + "-" + to.ToString("yyyyMMdd", Inv) + ".xlsx");
    }

    private string FileName(string ext)
    {
        string r = ddlReport.SelectedValue;
        string part = r == "issued" || r == "received" ? txtFrom.Text + "-" + txtTo.Text
                    : r == "detail" ? "S" + ddlLoan.SelectedValue
                    : (txtTo.Text.Length > 0 && r == "position" ? txtTo.Text : DateTime.Today.ToString("yyyy-MM-dd", Inv));

        return "Loan" + char.ToUpperInvariant(r[0]) + r.Substring(1) + "-" + Regex.Replace(part, "[^0-9A-Za-z-]", "") + "." + ext;
    }

    private void Message(string kind, string text)
    {
        litMsg.Text = "<div class=\"alert alert-" + kind + " py-2\">" + HttpUtility.HtmlEncode(text) + "</div>";
    }
}
