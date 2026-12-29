using System;
using System.Collections;
using System.Data;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Configuration;

public partial class ResetPassword : clsBasePage
{
    // Exception detail goes to App_Data/ErrorLog, never to the visitor.
    private void LogErrorDetail(string context, Exception ex)
    {
        try
        {
            string dir = Server.MapPath("~/App_Data/ErrorLog");
            System.IO.Directory.CreateDirectory(dir);
            System.IO.File.AppendAllText(System.IO.Path.Combine(dir, DateTime.Now.ToString("yyyy-MM-dd") + ".txt"),
                "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + context + Environment.NewLine + ex + Environment.NewLine + new string('-', 80) + Environment.NewLine);
        }
        catch { }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            string token = Request.QueryString["token"];

            if (string.IsNullOrWhiteSpace(token))
            {
                ShowInvalidLink();
                return;
            }

            if (!ValidateResetToken(token))
            {
                ShowInvalidLink();
                return;
            }

            hdnResetToken.Value = token;

            txtNewPassword.Focus();
        }
    }


    // ============================================================
    // VALIDATE RESET TOKEN
    // ============================================================

    private bool ValidateResetToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return false;

        string tokenHash = HashResetToken(token);

        cls_Database db = new cls_Database();

        SqlDataReader rs = null;

        try
        {
            string sql = @"
SELECT TOP 1
    Id,
    UserId,
    ExpiryDate,
    IsUsed
FROM dbo.UserPasswordReset
WHERE TokenHash = @TokenHash
ORDER BY Id DESC
";

            Hashtable ht = new Hashtable();

            ht["@TokenHash"] = tokenHash;

            if (!db.GetData(ref rs, sql, ht))
                return false;

            if (!rs.Read())
                return false;


            bool isUsed =
                rs["IsUsed"] != DBNull.Value &&
                Convert.ToBoolean(rs["IsUsed"]);


            if (isUsed)
                return false;


            DateTime expiryDate =
                Convert.ToDateTime(
                    rs["ExpiryDate"]);


            if (expiryDate <= DateTime.Now)
                return false;


            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            rs?.Close();
            db.CloseDatabase();
        }
    }


    // ============================================================
    // GET USER ID FROM TOKEN
    // ============================================================

    private int GetUserIdFromResetToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token))
            return 0;

        string tokenHash = HashResetToken(token);

        cls_Database db = new cls_Database();

        SqlDataReader rs = null;

        try
        {
            string sql = @"
SELECT TOP 1
    UserId
FROM dbo.UserPasswordReset
WHERE TokenHash = @TokenHash
  AND IsUsed = 0
  AND ExpiryDate > GETDATE()
ORDER BY Id DESC
";

            Hashtable ht = new Hashtable();

            ht["@TokenHash"] = tokenHash;

            if (!db.GetData(ref rs, sql, ht))
                return 0;

            if (!rs.Read())
                return 0;

            if (rs["UserId"] == DBNull.Value)
                return 0;

            return Convert.ToInt32(
                rs["UserId"]);
        }
        catch
        {
            return 0;
        }
        finally
        {
            rs?.Close();
            db.CloseDatabase();
        }
    }


    // ============================================================
    // HASH TOKEN
    // ============================================================

    private string HashResetToken(string token)
    {
        using (SHA256 sha = SHA256.Create())
        {
            byte[] bytes =
                Encoding.UTF8.GetBytes(token);

            byte[] hash =
                sha.ComputeHash(bytes);

            StringBuilder sb =
                new StringBuilder();

            foreach (byte b in hash)
            {
                sb.Append(
                    b.ToString("x2"));
            }

            return sb.ToString();
        }
    }


    // ============================================================
    // RESET PASSWORD
    // ============================================================

    protected void btnResetPassword_Click(
        object sender,
        EventArgs e)
    {
        string token =
            hdnResetToken.Value.Trim();


        // ========================================================
        // TOKEN VALIDATION
        // ========================================================

        if (string.IsNullOrWhiteSpace(token))
        {
            ShowInvalidLink();
            return;
        }


        if (!ValidateResetToken(token))
        {
            ShowInvalidLink();

            ShowToast(
                "This password reset link is invalid or has expired.",
                "error");

            return;
        }


        // ========================================================
        // PASSWORD VALUES
        // ========================================================

        string newPassword =
            txtNewPassword.Text;

        string confirmPassword =
            txtConfirmPassword.Text;


        // ========================================================
        // PASSWORD VALIDATION
        // ========================================================

        if (string.IsNullOrWhiteSpace(newPassword))
        {
            ShowToast(
                "New password is required.",
                "warning");

            return;
        }


        if (newPassword.Length < 6)
        {
            ShowToast(
                "Password must contain at least 6 characters.",
                "warning");

            return;
        }


        if (string.IsNullOrWhiteSpace(confirmPassword))
        {
            ShowToast(
                "Please confirm your new password.",
                "warning");

            return;
        }


        if (newPassword != confirmPassword)
        {
            ShowToast(
                "New password and confirm password do not match.",
                "warning");

            return;
        }


        // ========================================================
        // GET USER ID
        // ========================================================

        int userId =
            GetUserIdFromResetToken(token);


        if (userId <= 0)
        {
            ShowInvalidLink();

            ShowToast(
                "This password reset link is invalid or has expired.",
                "error");

            return;
        }


        // ========================================================
        // LOAD USER INFORMATION
        // ========================================================

        string email = "";
        string fullName = "";
        string userName = "";

        cls_Database dbUser =
            new cls_Database();

        SqlDataReader rsUser = null;

        try
        {
            string sql = @"
SELECT TOP 1
    UserId,
    UserName,
    FullName,
    Email
FROM dbo.User_mst
WHERE UserId = @UserId
  AND IsDeleted = 0
";

            Hashtable ht =
                new Hashtable();

            ht["@UserId"] =
                userId;


            if (!dbUser.GetData(
                ref rsUser,
                sql,
                ht))
            {
                ShowToast(
                    "Unable to load your account.",
                    "error");

                return;
            }


            if (!rsUser.Read())
            {
                ShowToast(
                    "User account was not found.",
                    "error");

                return;
            }


            userName =
                rsUser["UserName"] == DBNull.Value
                    ? ""
                    : rsUser["UserName"].ToString();


            fullName =
                rsUser["FullName"] == DBNull.Value
                    ? "KSVJ User"
                    : rsUser["FullName"].ToString();


            email =
                rsUser["Email"] == DBNull.Value
                    ? ""
                    : rsUser["Email"].ToString();
        }
        catch (Exception ex)
        {
            LogErrorDetail("ResetPassword page - loading account", ex);
            ShowToast(
                "Unable to load your account. Please try again or contact the administrator.",
                "error");

            return;
        }
        finally
        {
            rsUser?.Close();
            dbUser.CloseDatabase();
        }


        // ========================================================
        // UPDATE PASSWORD
        // ========================================================

        cls_Users user =
            new cls_Users
            {
                UserId =
                    userId.ToString(),

                NewPassword =
                    newPassword,

                // Self-service reset
                LastUpdateBy = "0"
            };


        if (!user.ResetPassword())
        {
            ShowToast(
                string.IsNullOrEmpty(user.ErrMessage)
                    ? "Unable to reset your password."
                    : user.ErrMessage,
                "error");

            return;
        }


        // ========================================================
        // MARK TOKEN AS USED
        // ========================================================

        cls_Database dbUsed =
            new cls_Database();

        try
        {
            string sql = @"
UPDATE dbo.UserPasswordReset
SET IsUsed = 1
WHERE TokenHash = @TokenHash
  AND UserId = @UserId
  AND IsUsed = 0
";

            Hashtable ht =
                new Hashtable();

            ht["@TokenHash"] =
                HashResetToken(token);

            ht["@UserId"] =
                userId;


            dbUsed.Execute(
                sql,
                ht);
        }
        catch
        {
            // Password has already been changed.
        }
        finally
        {
            dbUsed.CloseDatabase();
        }


        // ========================================================
        // SEND CONFIRMATION EMAIL
        // ========================================================

        SendPasswordChangedEmail(
            email,
            fullName,
            userName);


        // ========================================================
        // CLEAR FIELDS
        // ========================================================

        txtNewPassword.Text = "";
        txtConfirmPassword.Text = "";

        hdnResetToken.Value = "";


        // ========================================================
        // SUCCESS
        // ========================================================

        Session["RegisterSuccessMessage"] =
            "Your password has been changed successfully. You can now sign in with your new password.";


        Response.Redirect(
            "~/Login.aspx",
            false);

        Context.ApplicationInstance.CompleteRequest();
    }


    // ============================================================
    // INVALID LINK
    // ============================================================

    private void ShowInvalidLink()
    {
        pnlResetForm.Visible = false;
        pnlInvalidLink.Visible = true;
    }


    // ============================================================
    // PASSWORD CHANGED EMAIL
    // ============================================================

    private void SendPasswordChangedEmail(
        string email,
        string memberName,
        string userName)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(email))
                return;


            string smtpHost =
                ConfigurationManager.AppSettings[
                    "SMTP_Host"];

            int smtpPort =
                int.Parse(
                    ConfigurationManager.AppSettings[
                        "SMTP_Port"]);

            string smtpUser =
                ConfigurationManager.AppSettings[
                    "SMTP_Username"];

            string smtpPass =
                ConfigurationManager.AppSettings[
                    "SMTP_Password"];

            string smtpFrom =
                ConfigurationManager.AppSettings[
                    "SMTP_From"];

            int maxRetries =
                int.Parse(
                    ConfigurationManager.AppSettings[
                        "SMTP_MaxRetries"] ?? "3");

            bool ignoreCert =
                bool.Parse(
                    ConfigurationManager.AppSettings[
                        "SMTP_IgnoreInvalidCert"]
                    ?? "false");


            string emailBody =
                "<div style='font-family:Arial,sans-serif;" +
                "max-width:600px;margin:auto;" +
                "padding:25px;" +
                "border:1px solid #e5e9f0;" +
                "border-radius:10px;'>" +

                "<h2 style='color:#0d1f3c;'>" +
                "Password Changed Successfully" +
                "</h2>" +

                "<p>Dear " +
                HttpUtility.HtmlEncode(memberName) +
                ",</p>" +

                "<p>" +
                "Your KSVJ account password has been changed successfully." +
                "</p>" +

                (!string.IsNullOrWhiteSpace(userName)
                    ? "<p><strong>Username:</strong> " +
                      HttpUtility.HtmlEncode(userName) +
                      "</p>"
                    : "") +

                "<p style='color:#6b7280;'>" +
                "If you did not make this change, please contact " +
                "KSVJ Administration immediately." +
                "</p>" +

                "<p>" +
                "Regards,<br/>" +
                "<strong>KSVJ Administration</strong>" +
                "</p>" +

                "</div>";


            clsSendImplicitSslEmail.SendEmail(
                smtpHost,
                smtpPort,
                smtpUser,
                smtpPass,
                smtpFrom,
                "KSVJ",
                email.Trim(),
                "",
                "KSVJ Password Changed",
                emailBody,
                null,
                null,
                maxRetries,
                ignoreCert
            );
        }
        catch
        {
            // Email failure must not break password reset.
        }
    }
}