using System;

public partial class UserChangePassword : System.Web.UI.Page
{
    // NOTE: adjust to match your actual login session key names.
    private string CurrentUserId => Session["UserId"]?.ToString();

    protected void Page_Load(object sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(CurrentUserId))
        {
            Response.Redirect("~/Login.aspx");
        }
    }


    protected void btnBack_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/Dashboard.aspx");
    }


    protected void btnSave_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid)
            return;

        // Same strength rule as sign-in (App_Code/PasswordPolicy.cs), checked on the server too.
        var problems = PasswordPolicy.GetProblems(
            txtNewPassword.Text,
            Convert.ToString(Session["UserName"]),
            Convert.ToString(Session["CNICNo"]));

        if (problems.Count > 0)
        {
            toastrError(string.Join(" ", problems));
            return;
        }

        var usersObj = new cls_Users
        {
            UserId = CurrentUserId,
            UserPassword = txtCurrentPassword.Text,   // current password, encrypted inside ChangePassword()
            NewPassword = txtNewPassword.Text          // new password, encrypted inside ChangePassword()
        };

        if (usersObj.ChangePassword())
        {
            PasswordPolicy.AfterOwnPasswordSaved(Session, CurrentUserId, txtNewPassword.Text,
                Convert.ToString(Session["UserName"]), Convert.ToString(Session["CNICNo"]));

            toastrSuccess("Password updated successfully.");
            txtCurrentPassword.Text = "";
            txtNewPassword.Text = "";
            txtConfirmPassword.Text = "";
        }
        else
        {
            toastrError(string.IsNullOrEmpty(usersObj.ErrMessage) ? "Failed to update password." : usersObj.ErrMessage);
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
