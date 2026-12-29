using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class Admin_FiscalYearOBs : System.Web.UI.Page
{
    private double TotDebit = 0.0;
    private double TotCredit = 0.0;

    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    // The page works on the WORKING fiscal year of the login (Setup -> Working Fiscal Year). The one exception is a
    // read-only preview: ?id=<a CLOSED year of this company> shows that year's opening balances, nothing can be changed.
    private string WorkingYearId => Convert.ToString(Session["ActiveFYID"]);

    private string _viewYearId;
    private string ViewYearId
    {
        get
        {
            if (_viewYearId == null)
            {
                _viewYearId = WorkingYearId;
                string asked = (Request.QueryString["id"] ?? "").Trim();

                if (asked != "" && asked != WorkingYearId && FindYear(asked) != null && !FiscalYearSession.IsOpen(CurrentCompanyId, asked))
                    _viewYearId = asked;
            }
            return _viewYearId;
        }
    }

    private bool IsPreviewOfOtherYear => ViewYearId != WorkingYearId;

    private DataRow FindYear(string yearId)
    {
        DataTable dt = FiscalYearSession.List(CurrentCompanyId);

        if (dt != null)
            foreach (DataRow r in dt.Rows)
                if (Convert.ToString(r["FiscalYearId"]) == yearId)
                    return r;

        return null;
    }

    // a closed year (not marked Active) is shown but cannot be changed
    private bool YearIsOpen => FiscalYearSession.IsOpen(CurrentCompanyId, ViewYearId);

    protected void Page_Load(object sender, EventArgs e)
    {
        FiscalYearSession.EnsureSet(Session);

        if (!IsPostBack)
        {
            LoadFiscalYear();
            SetDate();
            ShowYearInfo();
            LoadReport();
        }
    }

    // the year line above the grid: open / closed, and a hint when ?id= asked for another year
    private void ShowYearInfo()
    {
        bool open = YearIsOpen;
        string name = Convert.ToString(Session["FYName"]);

        if (IsPreviewOfOtherYear)
        {
            DataRow yr = FindYear(ViewYearId);
            if (yr != null) name = Convert.ToString(yr["YearName"]);
        }

        string html;

        if (open)
            html = "<div class=\"alert alert-info py-2\">Opening balances of <b>" + HttpUtility.HtmlEncode(name) +
                   "</b> (open year). The year is the working fiscal year of this login: change it in Setup &rarr; Working Fiscal Year.</div>";
        else
            html = "<div class=\"alert alert-warning py-2\"><i class=\"fa-solid fa-lock me-1\"></i>Opening balances of <b>" + HttpUtility.HtmlEncode(name) +
                   "</b> - this fiscal year is <b>closed</b>: preview only, the balances cannot be changed.</div>";

        string asked = Request.QueryString["id"];

        if (!string.IsNullOrEmpty(asked) && asked != WorkingYearId && !IsPreviewOfOtherYear)
            html += "<div class=\"alert alert-secondary py-2\">Only closed fiscal years can be previewed here. To work on another year, choose it in Setup &rarr; Working Fiscal Year.</div>";

        litYearInfo.Text = html;
        lnkUpdate.Visible = open;
    }

    protected void SetDate()
    {
        var objFiscal = new clsFiscalYear();

        objFiscal.FiscalYearId = ViewYearId;
        objFiscal.CompanyID = CurrentCompanyId;

        if (objFiscal.Load())
        {
            txtDateFrom.Text = objFiscal.StartDate;
            txtDateTo.Text = objFiscal.EndDate;
            txtStatus.Text = YearIsOpen ? "Open" : "Closed";
        }
    }
    private void LoadFiscalYear()
    {
        var objFiscalYear = new clsFiscalYear();
        DataSet ds = new DataSet();

        objFiscalYear.CompanyID = CurrentCompanyId;

        if (!objFiscalYear.LoadAllRecords(ref ds) || ds.Tables.Count == 0)
            return;

        modGeneral.PopulateComboBox(ds, cboFiscalYear, "FiscalYearID", "YearName", "");

        if (cboFiscalYear.Items.FindByValue(ViewYearId) != null)
            cboFiscalYear.SelectedValue = ViewYearId;
    }
    private void LoadReport()
    {
        var objReport = new clsFiscalYear();
        DataSet dsReport = new DataSet();

        objReport.CompanyID = CurrentCompanyId;
        objReport.FiscalYearId = ViewYearId;

        if (!objReport.LoadAllRecordsFiscalYearOb(ref dsReport))
        {
            toastrError(objReport.ErrMessage);

            gvFiscalYear.Visible = false;
            pnlEmpty.Visible = true;

            return;
        }

        if (dsReport.Tables.Count > 0 &&
            dsReport.Tables[0].Rows.Count > 0)
        {
            gvFiscalYear.DataSource = dsReport.Tables[0].DefaultView;
            gvFiscalYear.DataBind();

            gvFiscalYear.Visible = true;
            pnlEmpty.Visible = false;
        }
        else
        {
            gvFiscalYear.DataSource = null;
            gvFiscalYear.DataBind();

            gvFiscalYear.Visible = false;
            pnlEmpty.Visible = true;
        }
    }

    protected void gvFiscalYear_RowDataBound(
    object sender,
    GridViewRowEventArgs e)
    {
        if (e.Row.RowType == DataControlRowType.DataRow)
        {
            var txtDebit =
                e.Row.FindControl("txtDebit") as TextBox;

            var txtCredit =
                e.Row.FindControl("txtCredit") as TextBox;

            if (!YearIsOpen)
            {
                if (txtDebit != null) txtDebit.ReadOnly = true;
                if (txtCredit != null) txtCredit.ReadOnly = true;
            }

            if (txtDebit != null)
            {
                double debit;

                if (double.TryParse(txtDebit.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out debit))
                    TotDebit += debit;
            }

            if (txtCredit != null)
            {
                double credit;

                if (double.TryParse(txtCredit.Text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out credit))
                    TotCredit += credit;
            }
        }

        if (e.Row.RowType == DataControlRowType.Footer)
        {
            e.Row.Cells[1].Text = "<b>Total</b>";
            e.Row.Cells[3].Text = "<b><span id=\"obTotD\">" + string.Format("{0:n2}", TotDebit) + "</span></b>";
            e.Row.Cells[4].Text = "<b><span id=\"obTotC\">" + string.Format("{0:n2}", TotCredit) + "</span></b>";

            TotCredit = 0;
            TotDebit = 0;
        }
    }

    protected void btnGetReport_Click(object sender, EventArgs e)
    {
        LoadReport();
    }

    protected void btnExcel_Click(object sender, EventArgs e)
    {
        LoadReport();

        if (gvFiscalYear.Rows.Count == 0)
        {
            toastrError("There are no opening balances to export.");
            return;
        }

        var title = new List<string>
        {
            "Fiscal Year Opening Balances - " + cboFiscalYear.SelectedItem.Text
        };

        clsExcelExport.StreamGridView(Context, gvFiscalYear,
            "FiscalYearOBs-" + cboFiscalYear.SelectedItem.Text + "-" + DateTime.Today.ToString("yyyyMMdd") + ".xlsx", title);
    }

    protected void lnkClose_click(object sender, EventArgs e)
    {
        if (Request.QueryString["bk"] == "coa")
        {
            Response.Redirect("ChartOfAccount.aspx");
        }
        else if (Request.QueryString["bk"] == "fy")
        {
            Response.Redirect("FiscalYear.aspx");
        }
        else
        {
            Response.Redirect("Dashboard.aspx");
        }
    }

    protected void lnkUpdate_Click(object sender, EventArgs e)
    {
        if (!YearIsOpen)
        {
            toastrError("This fiscal year is closed: its opening balances cannot be changed.");
            return;
        }

        // every amount must be a number, and total debit must equal total credit
        decimal sumD = 0, sumC = 0;

        foreach (GridViewRow chk in gvFiscalYear.Rows)
        {
            var cd = chk.FindControl("txtDebit") as TextBox;
            var cc = chk.FindControl("txtCredit") as TextBox;
            decimal vd = 0, vc = 0;

            string sd = cd == null ? "" : cd.Text.Trim();
            string sc = cc == null ? "" : cc.Text.Trim();

            if ((sd != "" && !decimal.TryParse(sd, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out vd)) || vd < 0 ||
                (sc != "" && !decimal.TryParse(sc, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out vc)) || vc < 0)
            {
                toastrError("Amounts must be numbers only (account " + Convert.ToString(gvFiscalYear.DataKeys[chk.RowIndex].Values[0]) + ").");
                return;
            }

            sumD += vd;
            sumC += vc;
        }

        if (Math.Round(sumD, 2) != Math.Round(sumC, 2))
        {
            toastrError("Total debit (" + sumD.ToString("n2") + ") and total credit (" + sumC.ToString("n2") + ") do not match. Update is allowed only when they match.");
            return;
        }

        var objUpdateOB = new clsFiscalYear();

        for (int index = 0; index < gvFiscalYear.Rows.Count; index++)
        {
            GridViewRow row = gvFiscalYear.Rows[index];

            string id = gvFiscalYear.DataKeys[index].Values[0].ToString();

            TextBox txtDebit =
                row.FindControl("txtDebit") as TextBox;

            TextBox txtCredit =
                row.FindControl("txtCredit") as TextBox;

            string debit = txtDebit != null && txtDebit.Text.Trim() != ""
                ? txtDebit.Text.Trim()
                : "0";

            string credit = txtCredit != null && txtCredit.Text.Trim() != ""
                ? txtCredit.Text.Trim()
                : "0";

            objUpdateOB.ID = id;
            objUpdateOB.Debit = debit;
            objUpdateOB.Credit = credit;
            objUpdateOB.CompanyID = CurrentCompanyId;

            if (!objUpdateOB.UpdateOpeningBalances())
            {
                toastrError("Error on Account ID : " + id);
                return;
            }
        }

        toastrSuccess("Updated Successfully");

        LoadReport();
    }

    private void toastrSuccess(string message)
    {
        string script = $"toastr.success('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        System.Web.UI.ScriptManager.RegisterStartupScript(this, GetType(), "toastrSuccess_" + Guid.NewGuid(), script, true);
    }

    private void toastrError(string message)
    {
        string script = $"toastr.error('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        System.Web.UI.ScriptManager.RegisterStartupScript(this, GetType(), "toastrError_" + Guid.NewGuid(), script, true);
    }
}