using System;
using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Security;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Security.Cryptography;
using System.Text;


public partial class Login : clsBasePage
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
        // ============================================================
        // PREVENT BROWSER CACHE
        // ============================================================

        Response.Cache.SetCacheability(
            HttpCacheability.NoCache);

        Response.Cache.SetNoStore();

        Response.Cache.SetExpires(
            DateTime.UtcNow.AddDays(-1));

        Response.Cache.SetValidUntilExpires(false);

        Response.AppendHeader(
            "Pragma",
            "no-cache");


        if (!IsPostBack)
        {
            // ========================================================
            // REGISTRATION / SUCCESS MESSAGE
            // ========================================================

            if (Session["RegisterSuccessMessage"] != null)
            {
                string message =
                    Session["RegisterSuccessMessage"].ToString();

                Session.Remove(
                    "RegisterSuccessMessage");

                ShowToast(
                    message,
                    "success");
            }


            // ========================================================
            // EXISTING LOGGED-IN USER CHECK
            // ========================================================

            if (!string.IsNullOrEmpty(AppSession.UserId))
            {
                bool wasUsernameLogin =
                    string.IsNullOrEmpty(
                        Session["CNICNo"]?.ToString());

                RedirectAfterLogin(
                    wasUsernameLogin);

                return;
            }

            txtCnic.Attributes.Add(
                "autocomplete",
                "off");

            txtUserName.Attributes.Add(
                "autocomplete",
                "off");
        }

        if (!IsPostBack)
        {
            string cnic =
                Request.QueryString["cnic"];

            // ========================================================
            // MEMBER QR SCAN  (Login?cnic=XXXXX-XXXXXXX-X)
            // Member found     -> Member tab, CNIC filled, password blank
            // Member not found -> "sorry, your data is not in the database" page
            // ========================================================

            if (!string.IsNullOrWhiteSpace(cnic))
            {
                cnic = cnic.Trim();

                int found = 0;          // 1 = found, 0 = not found, -1 = lookup failed
                bool accountExists = false;

                if (Regex.IsMatch(
                    cnic,
                    @"^\d{5}-\d{7}-\d{1}$"))
                {
                    found = LookupMember(cnic, out accountExists);
                }

                if (found == 0)
                {
                    Response.Redirect(
                        "~/MemberNotFound.aspx",
                        false);

                    Context.ApplicationInstance.CompleteRequest();

                    return;
                }

                rdoMember.Checked = true;

                rdoAdmin.Checked = false;

                pnlUserName.Visible = false;

                pnlCnic.Visible = true;

                register.Visible = true;

                txtCnic.Text = cnic;

                if (found == 1 && accountExists)
                {
                    ShowToast(
                        "Member found. Please enter your password to sign in.",
                        "success");

                    txtPassword.Focus();
                }
                else if (found == 1)
                {
                    ShowToast(
                        "Your CNIC is registered, but no login account exists yet. Please use \"Register here\" below to create one.",
                        "warning");
                }
            }
        }
    }

    // 1 = member found, 0 = not in tb_member_mst, -1 = database error.
    // accountExists tells whether a login (User_mst) was already created.
    private int LookupMember(string cnic, out bool accountExists)
    {
        accountExists = false;

        cls_Database db = new cls_Database();
        SqlDataReader rs = null;

        int memberId = 0;

        try
        {
            Hashtable ht = new Hashtable();
            ht["@CNICNo"] = cnic;

            if (!db.GetData(
                ref rs,
                @"SELECT TOP 1 MemberId
FROM dbo.tb_member_mst
WHERE REPLACE(CNICNo, '-', '') = REPLACE(@CNICNo, '-', '')",
                ht))
            {
                return -1;
            }

            if (!rs.Read())
                return 0;

            memberId = Convert.ToInt32(rs["MemberId"]);
        }
        catch
        {
            return -1;
        }
        finally
        {
            rs?.Close();
            db.CloseDatabase();
        }

        cls_Database dbUser = new cls_Database();
        SqlDataReader rsUser = null;

        try
        {
            Hashtable ht = new Hashtable();
            ht["@MemberId"] = memberId;
            ht["@CNICNo"] = cnic;

            if (dbUser.GetData(
                ref rsUser,
                @"SELECT TOP 1 UserId
FROM dbo.User_mst
WHERE MemberId = @MemberId
   OR REPLACE(CNICNo, '-', '') = REPLACE(@CNICNo, '-', '')",
                ht))
            {
                accountExists = rsUser.Read();
            }
        }
        catch
        {
            // member exists; treat the account check as unknown
        }
        finally
        {
            rsUser?.Close();
            dbUser.CloseDatabase();
        }

        return 1;
    }

    protected void rdoRole_CheckedChanged(object sender, EventArgs e)
    {
        pnlUserName.Visible = rdoAdmin.Checked;
        pnlCnic.Visible = rdoMember.Checked;
        register.Visible = rdoMember.Checked;
    }

    protected void btnLogin_Click(object sender, EventArgs e)
    {
        bool isUsernameLogin = rdoAdmin.Checked;

        if (string.IsNullOrWhiteSpace(txtPassword.Text))
        {
            ShowToast("Password is required.", "warning");
            return;
        }

        if (isUsernameLogin)
        {
            if (string.IsNullOrWhiteSpace(txtUserName.Text))
            {
                ShowToast("Username is required.", "warning");
                return;
            }
        }
        else
        {
            if (!Regex.IsMatch(
                txtCnic.Text.Trim(),
                @"^\d{5}-\d{7}-\d{1}$"))
            {
                ShowToast(
                    "Please enter a valid CNIC in the format XXXXX-XXXXXXX-X.",
                    "warning");

                return;
            }
        }

        cls_Users objUser = new cls_Users
        {
            UserName =
                isUsernameLogin
                    ? txtUserName.Text.Trim()
                    : null,

            CNICNo =
                isUsernameLogin
                    ? null
                    : txtCnic.Text.Trim(),

            UserPassword =
                txtPassword.Text.Trim()
        };

        if (!objUser.CheckLoginPW(isUsernameLogin))
        {
            ShowToast(
                "Invalid " +
                (isUsernameLogin ? "username" : "CNIC") +
                " or password.",
                "error");

            return;
        }

        // one sign-in per user (App_Code\clsAdminTools.cs)
        string signedInAt;
        if (!clsSignIns.CanSignIn(Context, Convert.ToInt32(objUser.UserId), out signedInAt))
        {
            ShowToast(clsSignIns.BlockedMessage(signedInAt), "warning");
            return;
        }

        AppSession.UserId = objUser.UserId;
        AppSession.UserName = objUser.UserName;
        AppSession.AdminName = objUser.FullName;
        AppSession.RoleId = objUser.RoleId;
        AppSession.CompanyId = objUser.CompanyId;
        AppSession.UserEmailId = objUser.Email;
        FiscalYearSession.Apply(Session, objUser.CompanyId);     // working year = the active fiscal year (changeable in Setup)

        Session["IsAdmin"] = objUser.IsAdmin;
        Session["MemberId"] = objUser.MemberId;
        Session["MemberShipNo"] = objUser.MemberShipNo;
        Session["CNICNo"] = objUser.CNICNo;
        Session["Gender"] = objUser.Gender;
        Session["ImagePath"] = objUser.ImagePath;
        //Session["ActiveFiscalYearId"] =
        //    objUser.ActiveFiscalYearId;

        FormsAuthentication.SetAuthCookie(
            objUser.UserName,
            false);

        RedirectAfterLogin(isUsernameLogin);
    }
    private void RedirectAfterLogin(bool isUsernameLogin)
    {
        string target = isUsernameLogin
            ? "~/Admin/Dashboard.aspx"
            : "~/Admin/Dashboard.aspx";

        Response.Redirect(
            target,
            false);

        Context.ApplicationInstance.CompleteRequest();
    }

    protected void btnCreateAccount_Click(object sender, EventArgs e)
    {
        Page.Validate("CreateAccForm");

        if (!Page.IsValid)
            return;

        string cnic = txtRegisterCnic.Text.Trim();

        int memberId = 0;
        string membershipNo = "";


        // =========================================================
        // 1. FIND REGISTERED MEMBER BY CNIC
        // =========================================================

        cls_Database db = new cls_Database();
        SqlDataReader rsMember = null;

        try
        {
            string sql = @"
SELECT TOP 1
    MemberId,
    MembershipNo
FROM dbo.tb_member_mst
WHERE REPLACE(CNICNo, '-', '') =
      REPLACE(@CNICNo, '-', '')
";

            Hashtable ht = new Hashtable();

            ht["@CNICNo"] = cnic;

            if (!db.GetData(ref rsMember, sql, ht))
            {
                ShowToast(
                    "Unable to check member information. " +
                    db.ErrMessage,
                    "error");

                return;
            }

            if (!rsMember.Read())
            {
                ShowToast(
                    "No registered member was found with this CNIC.",
                    "error");

                return;
            }

            memberId =
                Convert.ToInt32(
                    rsMember["MemberId"]);

            membershipNo =
                rsMember["MembershipNo"] == DBNull.Value
                    ? ""
                    : rsMember["MembershipNo"].ToString();
        }
        catch (Exception ex)
        {
            LogErrorDetail("Login page - checking member", ex);
            ShowToast(
                "Error while checking member. Please try again or contact the administrator.",
                "error");

            return;
        }
        finally
        {
            rsMember?.Close();
            db.CloseDatabase();
        }


        // =========================================================
        // 2. CHECK WHETHER ACCOUNT ALREADY EXISTS
        // =========================================================

        cls_Database dbCheck = new cls_Database();
        SqlDataReader rsUser = null;

        try
        {
            string sql = @"
SELECT TOP 1
    UserId,
    UserName
FROM dbo.User_mst
WHERE MemberId = @MemberId
   OR REPLACE(CNICNo, '-', '') =
      REPLACE(@CNICNo, '-', '')
";

            Hashtable ht = new Hashtable();

            ht["@MemberId"] = memberId;
            ht["@CNICNo"] = cnic;

            if (!dbCheck.GetData(ref rsUser, sql, ht))
            {
                ShowToast(
                    "Unable to check existing account. " +
                    dbCheck.ErrMessage,
                    "error");

                return;
            }

            if (rsUser.Read())
            {
                ShowToast(
                    "An account has already been created for this member.",
                    "error");

                return;
            }
        }
        catch (Exception ex)
        {
            LogErrorDetail("Login page - checking existing account", ex);
            ShowToast(
                "Error while checking existing account. Please try again or contact the administrator.",
                "error");

            return;
        }
        finally
        {
            rsUser?.Close();
            dbCheck.CloseDatabase();
        }


        // =========================================================
        // 3. CREATE USER ACCOUNT
        // =========================================================

        cls_Users user = new cls_Users();

        user.UserName =
            txtRegisterUsername.Text.Trim();

        user.UserPassword =
            txtRegisterPassword.Text;

        user.FullName =
            txtFirstName.Text.Trim() +
            " " +
            txtLastName.Text.Trim();

        user.Email =
            txtRegisterEmail.Text.Trim();

        user.CNICNo = cnic;

        user.MemberId =
            memberId.ToString();

        user.MemberShipNo =
            membershipNo;

        user.CompanyId = "1";

        user.RoleId = "15";

        user.IsActive = "1";

        user.IsPrincipal = "0";

        user.EmployeeId = "0";

        user.CountryId = "161";

        user.City = "";

        user.Gender = "0";

        user.Phone = "";

        user.PostCode = "";

        user.ProfilePhoto = "";

        user.FileExtenstion = "";

        user.LastUpdateBy = "0";


        // =========================================================
        // 4. INSERT USER
        // =========================================================

        if (!user.Add())
        {
            ShowToast(
                string.IsNullOrEmpty(user.ErrMessage)
                    ? "Unable to create account."
                    : user.ErrMessage,
                "error");

            return;
        }


        // =========================================================
        // 5. SUCCESS
        // =========================================================

        Session["RegisterSuccessMessage"] =
            "Account created successfully. You can now login.";

        Response.Redirect(
            "Login.aspx",
            false);

        Context.ApplicationInstance.CompleteRequest();
    }

    private string GenerateResetToken()
    {
        byte[] bytes = new byte[32];

        using (RandomNumberGenerator rng =
               RandomNumberGenerator.Create())
        {
            rng.GetBytes(bytes);
        }

        return Convert.ToBase64String(bytes)
            .Replace("+", "-")
            .Replace("/", "_")
            .Replace("=", "");
    }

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
    // FORGOT PASSWORD
    // ============================================================
    protected void btnSendResetLink_Click(object sender, EventArgs e)
    {
        // This button causes a full (non-UpdatePanel) postback, so the
        // client-side style.display toggle that shows this panel is lost on
        // reload - without this, every response (validation error, no email
        // on file, success, failure) snaps the page back to the plain Sign In
        // view, making the toast message easy to miss entirely.
        pnlLoginForm.Style["display"] = "none";
        pnlForgotPassword.Style["display"] = "block";
        pnlCreateAccount.Style["display"] = "none";
        bool isUsernameLogin = rdoAdmin.Checked;

        string searchValue =
            isUsernameLogin
                ? txtForgotUsername.Text.Trim()
                : txtForgotCnic.Text.Trim();


        // ========================================================
        // VALIDATION
        // ========================================================

        if (string.IsNullOrWhiteSpace(searchValue))
        {
            ShowToast(
                isUsernameLogin
                    ? "Username is required."
                    : "CNIC is required.",
                "warning");

            return;
        }


        // ========================================================
        // MEMBER CNIC VALIDATION
        // ========================================================

        if (!isUsernameLogin &&
            !Regex.IsMatch(
                searchValue,
                @"^\d{5}-\d{7}-\d{1}$"))
        {
            ShowToast(
                "Please enter a valid CNIC in the format XXXXX-XXXXXXX-X.",
                "warning");

            return;
        }


        // ========================================================
        // FIND ACCOUNT
        //
        // Admin/User  -> Username
        // Member      -> CNIC
        // ========================================================

        cls_Users user = new cls_Users();

        if (isUsernameLogin)
        {
            user.UserName = searchValue;
        }
        else
        {
            user.CNICNo = searchValue;
        }


        if (!user.FindForPasswordReset(isUsernameLogin))
        {
            // Do not reveal whether the account exists.
            ShowToast(
                "If an account exists with these details, a password reset link will be sent to its registered email address.",
                "success");

            return;
        }


        // ========================================================
        // GET ACCOUNT INFORMATION
        // ========================================================

        string userId = user.UserId;

        string fullName =
            string.IsNullOrWhiteSpace(user.FullName)
                ? "KSVJ User"
                : user.FullName;

        string email = user.Email;


        // ========================================================
        // EMAIL NOT AVAILABLE
        // ========================================================

        if (string.IsNullOrWhiteSpace(email))
        {
            ShowToast(
                "There is no email address on file for this account. Please contact the office for assistance.",
                "warning");

            return;
        }


        // ========================================================
        // GENERATE SECURE RESET TOKEN
        // ========================================================

        string token =
            GenerateResetToken();

        string tokenHash =
            HashResetToken(token);


        // ========================================================
        // INVALIDATE PREVIOUS UNUSED TOKENS
        // ========================================================

        cls_Database dbDelete =
            new cls_Database();

        try
        {
            string deleteSql = @"
UPDATE dbo.UserPasswordReset
SET IsUsed = 1
WHERE UserId = @UserId
  AND IsUsed = 0
";

            Hashtable ht =
                new Hashtable();

            ht["@UserId"] =
                Convert.ToInt32(userId);


            if (!dbDelete.Execute(
                deleteSql,
                ht))
            {
                // We can continue because a new token
                // will be created below.
            }
        }
        catch
        {
            // Do not expose database details to the user.
            // Continue with the new reset token.
        }
        finally
        {
            dbDelete.CloseDatabase();
        }


        // ========================================================
        // SAVE NEW RESET TOKEN
        // ========================================================

        cls_Database dbToken =
            new cls_Database();

        try
        {
            string insertSql = @"
INSERT INTO dbo.UserPasswordReset
(
    UserId,
    TokenHash,
    ExpiryDate,
    IsUsed
)
VALUES
(
    @UserId,
    @TokenHash,
    DATEADD(MINUTE, 30, GETDATE()),
    0
)
";

            Hashtable ht =
                new Hashtable();

            ht["@UserId"] =
                Convert.ToInt32(userId);

            ht["@TokenHash"] =
                tokenHash;


            if (!dbToken.Execute(
                insertSql,
                ht))
            {
                ShowToast(
                    "Unable to create password reset request.",
                    "error");

                return;
            }
        }
        catch (Exception ex)
        {
            LogErrorDetail("Login page - creating password reset request", ex);
            ShowToast(
                "Unable to create password reset request. Please try again or contact the administrator.",
                "error");

            return;
        }
        finally
        {
            dbToken.CloseDatabase();
        }


        // ========================================================
        // CREATE RESET LINK
        // ========================================================

        // Fixed public address from Web.config (QRBaseUrl), not the request's own Host header,
        // so a forged Host header cannot put another site's address into the reset e-mail.
        string baseUrl = ConfigurationManager.AppSettings["QRBaseUrl"];

        if (string.IsNullOrWhiteSpace(baseUrl))
            baseUrl = Request.Url.GetLeftPart(UriPartial.Authority);

        baseUrl = baseUrl.TrimEnd('/');

        string resetLink =
            baseUrl +
            ResolveUrl(
                "~/ResetPassword.aspx?token=" +
                HttpUtility.UrlEncode(token));


        // ========================================================
        // SEND RESET EMAIL
        // ========================================================

        bool emailSent = SendPasswordResetEmail(
            email,
            fullName,
            resetLink);


        // ========================================================
        // SUCCESS / FAILURE MESSAGE
        // ========================================================

        if (emailSent)
        {
            ShowToast(
                "A password reset link has been sent to " + email + ".",
                "success");
        }
        else
        {
            ShowToast(
                "We couldn't send the reset email right now. Please try again later or contact the office.",
                "error");
        }


        // ========================================================
        // CLEAR FORGOT PASSWORD FIELDS
        // ========================================================

        txtForgotUsername.Text = "";
        txtForgotCnic.Text = "";
    }

    private bool SendPasswordResetEmail(
        string email,
        string memberName,
        string resetLink)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;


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
                "KSVJ Password Reset" +
                "</h2>" +

                "<p>Dear " +
                HttpUtility.HtmlEncode(memberName) +
                ",</p>" +

                "<p>" +
                "We received a request to reset the password " +
                "for your KSVJ account." +
                "</p>" +

                "<p>" +
                "Click the button below to create a new password:" +
                "</p>" +

                "<p>" +

                "<a href='" +
                HttpUtility.HtmlAttributeEncode(resetLink) +
                "' " +

                "style='display:inline-block;" +
                "padding:12px 22px;" +
                "background:#3c8dbc;" +
                "color:#ffffff;" +
                "text-decoration:none;" +
                "border-radius:6px;" +
                "font-weight:bold;'>" +

                "Reset Password" +

                "</a>" +

                "</p>" +

                "<p style='color:#6b7280;'>" +
                "This password reset link will expire after " +
                "<strong>30 minutes</strong>." +
                "</p>" +

                "<p style='color:#6b7280;'>" +
                "If you did not request a password reset, " +
                "you can safely ignore this email." +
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
                "KSVJ Password Reset",
                emailBody,
                null,
                null,
                maxRetries,
                ignoreCert
            );

            return true;
        }
        catch
        {
            // Keep existing email behavior:
            // email failure does not break application flow.
            return false;
        }
    }


}