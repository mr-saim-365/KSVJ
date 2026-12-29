using System;
using System.Web.UI.WebControls;

public partial class CompanyDepartmentsManage : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string CurrentUserId => Session["UserId"]?.ToString();

    private string DepartmentIdParam => Request.QueryString["id"];
    private bool IsEditMode => !string.IsNullOrEmpty(DepartmentIdParam);

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {

            BindBranchDropdown();
            if (IsEditMode)
            {
                litPageTitle.Text = "Edit Department";
                LoadDepartmentForEdit(DepartmentIdParam);
            }
            else
            {
                litPageTitle.Text = "Add Department";
            }
        }
    }


    private void BindBranchDropdown()
    {
        var branchObj = new clsCompanyBranches { CompanyID = CurrentCompanyId };
        DropDownList ddl = ddlBranch;
        branchObj.FillDropDownBranches(ref ddl, "Select Branch");
    }

    private void LoadDepartmentForEdit(string departmentId)
    {
        var deptObj = new clsCompanyDepartments { DepartmentId = departmentId };

        if (!deptObj.LoadDepartment())
        {
            toastrError(deptObj.ErrMessage);
            Response.Redirect("~/Admin/CompanyDepartmentsList.aspx");
            return;
        }

        hdnDepartmentId.Value = deptObj.DepartmentId;
        txtName.Text = deptObj.DepartmentName;
        txtCode.Text = deptObj.DepartmentCode;
        ddlBranch.SelectedValue = deptObj.BranchId;
        txtApprovalSteps.Text = string.IsNullOrEmpty(deptObj.ApprovalSteps) ? "1" : deptObj.ApprovalSteps;
        chkIsActive.Checked = deptObj.IsActive == "1";
    }

    protected void btnBack_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/CompanyDepartmentsList.aspx");
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid)
            return;

        var deptObj = new clsCompanyDepartments
        {
            CompanyId = CurrentCompanyId,
            DepartmentName = txtName.Text.Trim(),
            DepartmentCode = txtCode.Text.Trim(),
            BranchId = ddlBranch.SelectedValue,
            ApprovalSteps = txtApprovalSteps.Text.Trim(),
            IsActive = chkIsActive.Checked ? "1" : "0"
        };

        bool success;

        if (IsEditMode)
        {
            deptObj.DepartmentId = DepartmentIdParam;
            deptObj.ModifiedBy = CurrentUserId;
            success = deptObj.UpdateDepartment();
        }
        else
        {
            deptObj.CreatedBy = CurrentUserId;
            success = deptObj.InsertDepartment();
        }

        if (success)
        {
            new clsAppActivityHistory().LogActivity(
                "Company_Departments", deptObj.DepartmentId, IsEditMode ? "Updated" : "Created",
                CurrentUserId, $"{(IsEditMode ? "Updated" : "Created")} department '{deptObj.DepartmentName}'");

            toastrSuccess(IsEditMode ? "Department updated successfully." : "Department created successfully.");
            Response.Redirect("~/Admin/CompanyDepartmentsList.aspx");
        }
        else
        {
            toastrError(string.IsNullOrEmpty(deptObj.ErrMessage) ? "Failed to save department." : deptObj.ErrMessage);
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
