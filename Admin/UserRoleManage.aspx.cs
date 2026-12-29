using System;

public partial class UserRoleManage : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string CurrentUserId => Session["UserId"]?.ToString();

    private string RoleIdParam => Request.QueryString["id"];
    private bool IsEditMode => !string.IsNullOrEmpty(RoleIdParam);

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            if (IsEditMode)
            {
                litPageTitle.Text = "Edit Role";
                LoadRoleForEdit(RoleIdParam);
            }
            else
            {
                litPageTitle.Text = "Add Role";
            }
        }
    }

    private void LoadRoleForEdit(string roleId)
    {
        var roleObj = new clsRoleType
        {
            RoleId = roleId,
            CompanyID = CurrentCompanyId
        };

        if (!roleObj.Load())
        {
            toastrError(roleObj.ErrMessage);
            Response.Redirect("~/Admin/UserRoleList.aspx");
            return;
        }

        hdnRoleId.Value = roleObj.RoleId;
        txtRoleName.Text = roleObj.RoleName;
    }

    protected void btnBack_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/UserRoleList.aspx");
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid)
            return;

        var roleObj = new clsRoleType
        {
            RoleName = txtRoleName.Text.Trim(),
            CompanyID = CurrentCompanyId,
            LastUpdateUser = CurrentUserId
        };

        bool success;

        if (IsEditMode)
        {
            roleObj.RoleId = RoleIdParam;
            success = roleObj.Save();
        }
        else
        {
            success = roleObj.Add();
        }

        if (success)
        {
            toastrSuccess(IsEditMode ? "Role updated successfully." : "Role created successfully.");
            Response.Redirect("~/Admin/UserRoleList.aspx");
        }
        else
        {
            toastrError(string.IsNullOrEmpty(roleObj.ErrMessage) ? "Failed to save role." : roleObj.ErrMessage);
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
