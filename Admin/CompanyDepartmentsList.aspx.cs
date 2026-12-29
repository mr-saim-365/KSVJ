using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class CompanyDepartmentsList : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string CurrentUserId => Session["UserId"]?.ToString();

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindGrid();
        }
    }

    private void BindGrid()
    {
        var deptObj = new clsCompanyDepartments
        {
            CompanyId = CurrentCompanyId,
            SearchText = txtSearch.Text.Trim(),
            IsActive = "" // show both Active and Inactive - the Status column already displays which
        };

        DataSet ds = new DataSet();

        if (!deptObj.LoadDepartmentList(ref ds))
        {
            toastrError(deptObj.ErrMessage);
            pnlEmpty.Visible = true;
            gvDepartments.DataSource = null;
            gvDepartments.DataBind();
            return;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            pnlEmpty.Visible = true;
            gvDepartments.DataSource = null;
            gvDepartments.DataBind();
            return;
        }

        pnlEmpty.Visible = false;
        gvDepartments.DataSource = ds.Tables[0];
        gvDepartments.DataBind();
    }

    protected void btnSearch_Click(object sender, EventArgs e)
    {
        gvDepartments.PageIndex = 0;
        BindGrid();
    }

    protected void btnRefresh_Click(object sender, EventArgs e)
    {
        txtSearch.Text = "";
        gvDepartments.PageIndex = 0;
        BindGrid();
    }

    protected void btnAddDepartment_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/CompanyDepartmentsManage.aspx");
    }

    protected void gvDepartments_PageIndexChanging(object sender, GridViewPageEventArgs e)
    {
        gvDepartments.PageIndex = e.NewPageIndex;
        BindGrid();
    }

    protected void gvDepartments_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string departmentId = e.CommandArgument.ToString();

        switch (e.CommandName)
        {
            case "EditDepartment":
                Response.Redirect("~/Admin/CompanyDepartmentsManage.aspx?id=" + Server.UrlEncode(departmentId));
                break;

            case "DeleteDepartment":
                DeleteDepartment(departmentId);
                break;
        }
    }

    private void DeleteDepartment(string departmentId)
    {
        var deptObj = new clsCompanyDepartments
        {
            DepartmentId = departmentId,
            ModifiedBy = CurrentUserId
        };

        if (deptObj.DeleteDepartment())
        {
            toastrSuccess("Department deleted successfully.");
            BindGrid();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(deptObj.ErrMessage) ? "Failed to delete department." : deptObj.ErrMessage);
        }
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
