using iTextSharp.text;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Windows.Controls;

public partial class Admin_FiscalYear : System.Web.UI.Page
{

    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string CurrentUserId => Session["UserId"]?.ToString();


    protected void Page_PreRender(object sender, EventArgs e)
    {
        if (gvFiscal.Visible && gvFiscal.Rows.Count > 0)
        {
            gvFiscal.UseAccessibleHeader = true;
            gvFiscal.HeaderRow.TableSection = TableRowSection.TableHeader;
        }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            ActiveYear.Value = "0";
            LoadgvFiscal();
        }
    }

    private void LoadFiscalYear(string fiscalYearId)
    {
        var objFiscalYear = new clsFiscalYear
        {
            FiscalYearId = fiscalYearId,
            CompanyID = CurrentCompanyId
        };

        if (!objFiscalYear.Load())
        {
            toastrError(objFiscalYear.ErrMessage);
            return;
        }

        hdnFiscalYearId.Value = fiscalYearId;

        txtYearName.Text = objFiscalYear.YearName;
        txtStartDate.Text = objFiscalYear.StartDate;
        txtEndDate.Text = objFiscalYear.EndDate;
        rdStatus.SelectedValue =
       objFiscalYear.Active == "True" || objFiscalYear.Active == "1"
           ? "1"
           : "0";

        litFormTitle.Text = "Edit Fiscal Year";
        pnlFiscalYearForm.Visible = true;
    }

    private void ClearForm()
    {
        hdnFiscalYearId.Value = "";

        txtYearName.Text = "";
        txtStartDate.Text = "";
        txtEndDate.Text = "";
        rdStatus.SelectedValue = "1";

        litFormTitle.Text = "Add Fiscal Year";
    }

    protected void btnAddNew_Click(object sender, EventArgs e)
    {
        if (ActiveYear.Value == "1")
        {
            toastrError("Cannot add new fiscal year while an active fiscal year exists.");
            return;
        }

        ClearForm();

        pnlFiscalYearForm.Visible = true;
    }

    protected void btnFormCancel_Click(object sender, EventArgs e)
    {
        ClearForm();

        pnlFiscalYearForm.Visible = false;
    }
    protected void lnkEdit_Click(object sender, EventArgs e)
    {
        LinkButton lnkEdit = sender as LinkButton;

        if (lnkEdit == null)
            return;

        // a closed fiscal year can only be viewed
        if (!FiscalYearSession.IsOpen(CurrentCompanyId, lnkEdit.CommandArgument))
        {
            toastrError("This fiscal year is closed: it can only be viewed.");
            return;
        }

        LoadFiscalYear(lnkEdit.CommandArgument);
    }

    private void ShowEmptyState()
    {
        pnlEmpty.Visible = true;
        gvFiscal.Visible = false;

        gvFiscal.DataSource = null;
        gvFiscal.DataBind();
    }

    private void LoadgvFiscal()
    {
        var objFiscal = new clsFiscalYear();
        DataSet ds = new DataSet();

        objFiscal.CompanyID = CurrentCompanyId;

        if (!objFiscal.LoadAllRecords(ref ds))
        {
            toastrError(objFiscal.ErrMessage);
            ShowEmptyState();
            return;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            ShowEmptyState();
            return;
        }

        pnlEmpty.Visible = false;
        gvFiscal.Visible = true;
        gvFiscal.DataSource = ds.Tables[0];
        gvFiscal.DataBind();

    }

    // End must be after start, and the range must not touch any other fiscal year of the company.
    // Returns an error message, or null when the dates are fine. editingId = the year being edited (skipped).
    private string CheckFiscalYearDates(string startText, string endText, string editingId)
    {
        DateTime start, end;
        var inv = System.Globalization.CultureInfo.InvariantCulture;

        if (!DateTime.TryParseExact(startText, modGeneral.SHORTDATEFORMATDISPLAY, inv, System.Globalization.DateTimeStyles.None, out start) ||
            !DateTime.TryParseExact(endText, modGeneral.SHORTDATEFORMATDISPLAY, inv, System.Globalization.DateTimeStyles.None, out end))
            return "Enter the start and end dates as dd-MM-yyyy.";

        if (end.Date <= start.Date)
            return "The end date must be after the start date.";

        DataTable years = FiscalYearSession.List(CurrentCompanyId);

        if (years != null)
        {
            foreach (DataRow r in years.Rows)
            {
                if (!string.IsNullOrEmpty(editingId) && Convert.ToString(r["FiscalYearId"]) == editingId)
                    continue;

                DateTime s = Convert.ToDateTime(r["StartDate"]).Date;
                DateTime e = Convert.ToDateTime(r["EndDate"]).Date;

                if (start.Date <= e && end.Date >= s)
                    return "These dates overlap fiscal year " + Convert.ToString(r["YearName"]) +
                           " (" + s.ToString(modGeneral.SHORTDATEFORMATDISPLAY) + " to " + e.ToString(modGeneral.SHORTDATEFORMATDISPLAY) + ").";
            }
        }

        return null;
    }

    protected void btnSaveFiscalYear_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid)
            return;

        string dateError = CheckFiscalYearDates(txtStartDate.Text.Trim(), txtEndDate.Text.Trim(), hdnFiscalYearId.Value);

        if (dateError != null)
        {
            toastrError(dateError);
            return;
        }

        var objFiscalYear = new clsFiscalYear();

        objFiscalYear.CompanyID = CurrentCompanyId;
        objFiscalYear.YearName = txtYearName.Text.Trim();
        objFiscalYear.StartDate = txtStartDate.Text.Trim();
        objFiscalYear.EndDate = txtEndDate.Text.Trim();
        objFiscalYear.Active = rdStatus.SelectedValue;
        objFiscalYear.LastUpdateUser = CurrentUserId;

        // Edit
        if (!string.IsNullOrWhiteSpace(hdnFiscalYearId.Value))
        {
            if (!FiscalYearSession.IsOpen(CurrentCompanyId, hdnFiscalYearId.Value))
            {
                toastrError("This fiscal year is closed: it can only be viewed.");
                return;
            }

            objFiscalYear.FiscalYearId = hdnFiscalYearId.Value;

            if (!objFiscalYear.Save())
            {
                toastrError(objFiscalYear.ErrMessage);
                return;
            }

            toastrSuccess("Fiscal Year updated successfully.");
        }
        // Add
        else
        {
            if (!objFiscalYear.Add())
            {
                toastrError(objFiscalYear.ErrMessage);
                return;
            }

            toastrSuccess("Fiscal Year added successfully.");
        }

        pnlFiscalYearForm.Visible = false;
        LoadgvFiscal();
    }

    protected void gvFiscal_RowDataBound(
    object sender,
    GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow)
            return;

        var lnkEdit = e.Row.FindControl("lnkEdit") as LinkButton;
        var lnkUpdateOB = e.Row.FindControl("lnkUpdateOB") as LinkButton;

        bool active = e.Row.Cells[3].Text == "True";
        string rowId = Convert.ToString(DataBinder.Eval(e.Row.DataItem, "FiscalYearId"));
        bool isWorkingYear = rowId == Convert.ToString(Session["ActiveFYID"]);

        if (active)
            ActiveYear.Value = "1";

        e.Row.Cells[3].Text = active ? "Active" : "Closed";

        // only the active year can be edited; years are never deleted here
        if (lnkEdit != null)
            lnkEdit.Visible = active;

        // the working year opens its balances (editable when active); every closed year can be previewed read-only
        if (lnkUpdateOB != null)
        {
            lnkUpdateOB.Visible = isWorkingYear || !active;
            lnkUpdateOB.Text = active
                ? "<i class=\"fa-solid fa-pen-to-square me-1\"></i> Update Opening Balances"
                : "<i class=\"fa-solid fa-eye me-1\"></i> Preview Opening Balances";
        }
    }

    protected void lnkUpdateOpeningBalances_Click(
    object sender,
    EventArgs e)
    {
        // the working year opens as is; any other year is a read-only preview (FiscalYearOBs.aspx accepts closed years only)
        string id = Convert.ToString(((LinkButton)sender).CommandArgument);

        if (id == Convert.ToString(Session["ActiveFYID"]))
            Response.Redirect("FiscalYearOBs.aspx?bk=fy");
        else
            Response.Redirect("FiscalYearOBs.aspx?bk=fy&id=" + Server.UrlEncode(id));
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