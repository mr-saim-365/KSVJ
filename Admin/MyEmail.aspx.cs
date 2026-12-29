using System;
using System.Configuration;
using System.Data;

public partial class MyEmailPage : ControlReportPage      // staff only, never a member
{
    private int UserId
    {
        get { int id; return int.TryParse(Convert.ToString(Session["UserId"]), out id) ? id : 0; }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack) ShowUser();
    }

    private void ShowUser()
    {
        DataRow user = new clsUserMail().User(UserId);
        bool saved = user != null && (bool)user["HasPassword"];
        txtEmail.Text = user == null ? "" : (string)user["Email"];
        litState.Text = saved ? "A password is saved (stored encrypted). Type a new one to replace it." : "No password saved yet.";
        btnTest.Visible = btnRemove.Visible = saved;
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        if (txtPassword.Text.Length == 0) { Toast("error", "Type your mailbox password."); return; }

        var store = new clsUserMail();
        if (!store.SavePassword(UserId, txtPassword.Text)) { Toast("error", store.ErrMessage); return; }

        Toast("success", "Password saved. Send yourself a test to check it.");
        ShowUser();
    }

    protected void btnRemove_Click(object sender, EventArgs e)
    {
        var store = new clsUserMail();
        if (!store.RemovePassword(UserId)) { Toast("error", store.ErrMessage); return; }
        Toast("success", "Password removed. Your mail now goes from the general sender.");
        ShowUser();
    }

    protected void btnTest_Click(object sender, EventArgs e)
    {
        try
        {
            // the general account is passed in; the sender swaps in this user's mailbox
            clsSendImplicitSslEmail.SendEmail(
                ConfigurationManager.AppSettings["SMTP_Host"], int.Parse(ConfigurationManager.AppSettings["SMTP_Port"]),
                ConfigurationManager.AppSettings["SMTP_Username"], ConfigurationManager.AppSettings["SMTP_Password"],
                ConfigurationManager.AppSettings["SMTP_From"], "KSVJ", txtEmail.Text, "", "KSVJ test email",
                "<p>This is a test from your own mailbox.</p>", null, "", 1, false, "Test");
            Toast("success", "Test email sent to " + txtEmail.Text + ".");
        }
        catch (Exception ex)
        {
            Toast("error", "Test email failed: " + ex.Message);
        }
    }
}
