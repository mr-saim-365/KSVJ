using System;
using System.Configuration;
using System.Net.Mail;

public partial class EmailSettingsPage : SuperUserPage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack) Show();
    }

    private void Show()
    {
        var store = new clsMailStore();
        var row = store.Saved();
        bool saved = row != null;
        txtDomain.Text = saved ? Convert.ToString(row["DomainName"]) : "";

        txtHost.Text = ConfigurationManager.AppSettings["SMTP_Host"];
        txtPort.Text = ConfigurationManager.AppSettings["SMTP_Port"];
        txtUser.Text = ConfigurationManager.AppSettings["SMTP_Username"];
        txtFrom.Text = ConfigurationManager.AppSettings["SMTP_From"];
        litSource.Text = saved ? "The site is sending with the settings saved here." : "The site is sending with the settings in Web.config.";
        btnReset.Visible = saved;
    }

    private static bool IsEmail(string value)
    {
        try { return new MailAddress(value).Address == value; }
        catch (Exception) { return false; }
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        string host = txtHost.Text.Trim(), user = txtUser.Text.Trim(), from = txtFrom.Text.Trim();
        int port, userId;

        if (host.Length == 0) { Toast("error", "Enter the SMTP server."); return; }
        if (!int.TryParse(txtPort.Text.Trim(), out port) || port < 1 || port > 65535) { Toast("error", "Enter a valid port (465 or 587)."); return; }
        if (!IsEmail(user) || !IsEmail(from)) { Toast("error", "Enter valid email addresses."); return; }
        string domain = txtDomain.Text.Trim().TrimStart('@').ToLowerInvariant();
        if (domain.Length > 0 && !System.Text.RegularExpressions.Regex.IsMatch(domain, @"^[a-z0-9-]+(\.[a-z0-9-]+)+$")) { Toast("error", "Enter the domain like example.org."); return; }
        if (!clsUserMail.InDomain(from, domain)) { Toast("error", "The From address must be an @" + domain + " address."); return; }
        int.TryParse(Convert.ToString(Session["UserId"]), out userId);

        var store = new clsMailStore();
        if (!store.Save(host, port, user, txtPassword.Text, from, domain, userId)) { Toast("error", store.ErrMessage); return; }

        Toast("success", "Email settings saved.");
        Show();
    }

    protected void btnReset_Click(object sender, EventArgs e)
    {
        var store = new clsMailStore();
        if (!store.Remove()) { Toast("error", store.ErrMessage); return; }
        Toast("success", "Back to the Web.config values.");
        Show();
    }

    protected void btnTest_Click(object sender, EventArgs e)
    {
        string to = txtTestTo.Text.Trim();
        if (!IsEmail(to)) { Toast("error", "Enter a valid address for the test."); return; }

        try
        {
            Context.Items["mail.general"] = true;       // test the general email, not my own mailbox
            clsSendImplicitSslEmail.SendEmail(
                ConfigurationManager.AppSettings["SMTP_Host"], int.Parse(ConfigurationManager.AppSettings["SMTP_Port"]),
                ConfigurationManager.AppSettings["SMTP_Username"], ConfigurationManager.AppSettings["SMTP_Password"],
                ConfigurationManager.AppSettings["SMTP_From"], "KSVJ", to, "", "KSVJ test email",
                "<p>This is a test message. If you can read it, the email settings work.</p>", null, "", 1, false, "Test");
            Toast("success", "Test email sent to " + to + ".");
        }
        catch (Exception ex)
        {
            Toast("error", "Test email failed: " + ex.Message);
        }
    }
}
