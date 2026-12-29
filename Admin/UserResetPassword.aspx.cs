using System;

public partial class UserResetPassword : System.Web.UI.Page
{
    // NOTE: adjust to match your actual login session key names.
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string CurrentAdminId => Session["UserId"]?.ToString();

    private string TargetUserId => Request.QueryString["id"];

    protected void Page_Load(object sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(TargetUserId))
        {
            Response.Redirect("~/Admin/UserList.aspx");
            return;
        }

        if (!IsPostBack)
        {
            hdnUserId.Value = TargetUserId;
            LoadTargetUserName();
            pnlCustomPassword.Visible = false;
        }
    }

    private void LoadTargetUserName()
    {
        var usersObj = new cls_Users
        {
            UserId = TargetUserId,
            CompanyId = CurrentCompanyId
        };

        if (usersObj.Load())
        {
            litUserName.Text = usersObj.UserName;
        }
        else
        {
            toastrError(usersObj.ErrMessage);
            Response.Redirect("~/Admin/UserList.aspx");
        }
    }

    protected void rbMode_CheckedChanged(object sender, EventArgs e)
    {
        pnlCustomPassword.Visible = rbCustom.Checked;
        pnlGeneratedPassword.Visible = false;

        rfvNewPassword.Enabled = rbCustom.Checked;
        revNewPassword.Enabled = rbCustom.Checked;
        cvConfirmPassword.Enabled = rbCustom.Checked;
    }

    protected void btnBack_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/UserList.aspx");
    }

    protected void btnResetPassword_Click(object sender, EventArgs e)
    {
        if (rbCustom.Checked && !Page.IsValid)
            return;

        string newPassword = rbGenerate.Checked
            ? modGeneral.GeneratePassword()
            : txtNewPassword.Text;

        var usersObj = new cls_Users
        {
            UserId = hdnUserId.Value,
            NewPassword = newPassword,
            LastUpdateBy = CurrentAdminId
        };

        if (usersObj.ResetPassword())
        {
            // A password set by an administrator is known to someone else: the user must choose
            // their own at the next sign-in (ForceChangePassword.aspx, see App_Code/PasswordPolicy.cs).
            if (hdnUserId.Value != CurrentAdminId)
                PasswordPolicy.SetStoredFlag(hdnUserId.Value, true);

            toastrSuccess("Password reset successfully. The user will be asked to choose a new password at the next sign-in.");

            if (rbGenerate.Checked)
            {
                litGeneratedPassword.Text = newPassword;
                pnlGeneratedPassword.Visible = true;
            }
            else
            {
                txtNewPassword.Text = "";
                txtConfirmPassword.Text = "";
                pnlGeneratedPassword.Visible = false;
            }
        }
        else
        {
            toastrError(string.IsNullOrEmpty(usersObj.ErrMessage) ? "Failed to reset password." : usersObj.ErrMessage);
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
