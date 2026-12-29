using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

// Member Education Support Detail: education support payments per member / child, with Excel export.
// Page -> clsmemberSupportPayments.SearchSupportPaymentsMemberWiseRpt
public partial class Admin_MemberEducationSupportDetail : System.Web.UI.Page
{
    // Index of the "Amt Paid" cell in the grid (the footer total goes here).
    // Update it if columns are added/removed before that column in the .aspx.
    private const int DebitColumn = 16;

    private decimal totalDebit = 0;

    private string CurrentCompanyId => Session["CompanyID"]?.ToString();

    protected void Page_PreRender(object sender, EventArgs e)
    {
        if (gvEductionSupportDetail.Visible && gvEductionSupportDetail.Rows.Count > 0)
        {
            gvEductionSupportDetail.HeaderRow.TableSection = TableRowSection.TableHeader;
        }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsPostBack)
            return;

        LoadMemberShipNo();
        LoadFamilyName();
        LoadSupportType();
        LoadSchoolName();
        SetDate();
    }

    private void LoadSupportType()
    {
        var obj = new clsmemberSupportPayments
        {
            SupportType = "1",
            CompanyID = CurrentCompanyId
        };
        var ds = new DataSet();

        if (!obj.SearchSupportPaymentTypes(ref ds))
            return;

        modGeneral.PopulateComboBox(ds, cboPaymentFor, "SupportID", "SupportName", "Select Payment For");
        SelectIfExists(cboPaymentFor, "1");
    }

    private void LoadFamilyName()
    {
        var obj = new clsmembers { CompanyID = CurrentCompanyId };
        var ds = new DataSet();

        if (obj.SearchFamilyName(ref ds))
            modGeneral.PopulateComboBox(ds, cboFamily, "FamilyID", "FamilyName", "Select Family Name");
    }

    private void LoadMemberShipNo()
    {
        var obj = new clsmemberSupportPayments { CompanyID = CurrentCompanyId };
        var ds = new DataSet();

        if (obj.LoadMemberShipNo(ref ds))
            modGeneral.PopulateComboBox(ds, cboMembershipNo, "MemberId", "MemberShipNo", "Select");
    }

    private void LoadSchoolName()
    {
        var obj = new clsmemberSupportPayments { CompanyID = CurrentCompanyId };
        var ds = new DataSet();

        if (obj.LoadSchoolNames(ref ds))
            modGeneral.PopulateComboBox(ds, cboEducationCentreName, "SchoolName", "SchoolName", "Select");
    }

    // Both dates default to today (same result as the VB version)
    private void SetDate()
    {
        string today = DateTime.Today.ToString("dd-MM-yyyy");
        txtDateFrom.Text = today;
        txtDateTo.Text = today;
    }

    private static void SelectIfExists(DropDownList ddl, string value)
    {
        if (!string.IsNullOrEmpty(value) && ddl.Items.FindByValue(value) != null)
            ddl.SelectedValue = value;
    }

    private bool LoadReport()
    {
        if (cboPaymentFor.SelectedValue == "0")
        {
            toastrError("Please select a payment account.");
            ShowEmptyState();
            return false;
        }

        var obj = new clsmemberSupportPayments
        {
            DateFrom = txtDateFrom.Text.Trim(),
            DateTo = txtDateTo.Text.Trim(),
            CompanyID = CurrentCompanyId,
            FamilyID = cboFamily.SelectedValue,
            DaughterOfJamat = cboDaughterOfJamat.SelectedValue,
            Gender = cboGender.SelectedValue,
            SupportId = cboPaymentFor.SelectedValue,
            SchoolName = cboEducationCentreName.SelectedValue,
            memberId = cboMembershipNo.SelectedValue,
            EqualId = "1",
            OneTimeOrMonthly = "0"
        };

        var ds = new DataSet();

        if (!obj.SearchSupportPaymentsMemberWiseRpt(ref ds))
        {
            toastrError(obj.ErrMessage);
            ShowEmptyState();
            return false;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            toastrError("No record exists for these filters.");
            ShowEmptyState();
            return false;
        }

        totalDebit = 0;
        pnlEmpty.Visible = false;
        gvEductionSupportDetail.Visible = true;
        gvEductionSupportDetail.DataSource = ds.Tables[0];
        gvEductionSupportDetail.DataBind();

        lnkExcel.Visible = true;
        return true;
    }

    private void ShowEmptyState()
    {
        pnlEmpty.Visible = true;
        lnkExcel.Visible = false;
        gvEductionSupportDetail.Visible = false;
        gvEductionSupportDetail.DataSource = null;
        gvEductionSupportDetail.DataBind();
    }
    //private void ClearGrid()
    //{
    //    gvEductionSupportDetail.DataSource = null;
    //    gvEductionSupportDetail.DataBind();
    //    lnkExcel.Visible = false;
    //}

    protected void btnGetReport_Click(object sender, EventArgs e)
    {
        LoadReport();
    }

    protected void gvEductionSupportDetail_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType == DataControlRowType.DataRow)
        {
            var drv = (DataRowView)e.Row.DataItem;
            totalDebit += ToDecimal(drv["Debit"]);
        }
        else if (e.Row.RowType == DataControlRowType.Footer && e.Row.Cells.Count > DebitColumn)
        {
            e.Row.Cells[DebitColumn - 1].Text = "Total";
            e.Row.Cells[DebitColumn - 1].HorizontalAlign = HorizontalAlign.Right;
            e.Row.Cells[DebitColumn - 1].Font.Bold = true;

            e.Row.Cells[DebitColumn].Text = totalDebit.ToString("n2");
            e.Row.Cells[DebitColumn].HorizontalAlign = HorizontalAlign.Right;
            e.Row.Cells[DebitColumn].Font.Bold = true;
        }
    }

    protected void lnkExcel_Click(object sender, EventArgs e)
    {
        if (!LoadReport())
            return;

        var titles = new List<string>
    {
        "Member Education Support Detail",
        "Date: " + DateTime.Today.ToString("dd-MMM-yyyy")
    };

        clsExcelExport.StreamGridView(Context, gvEductionSupportDetail,
            "MemberEducationSupportDetail-" + DateTime.Today.ToString("yyyyMMdd"), titles, true);
    }


    // Lets the GridView render outside a <form> for the export
    public override void VerifyRenderingInServerForm(Control control)
    {
    }

    // ---------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------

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

    private static decimal ToDecimal(object value)
    {
        if (value == null || value == DBNull.Value)
            return 0;

        return decimal.TryParse(Convert.ToString(value), out decimal d) ? d : 0;
    }
}
