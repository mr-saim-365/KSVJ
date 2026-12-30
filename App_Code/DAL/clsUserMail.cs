using System;
using System.Collections;
using System.Configuration;
using System.Data;
using System.Net.Mail;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Security;

// A staff user's own mailbox: the e-mail address of the user record + the mailbox password (tb_user_mail, encrypted).
// Mail that a signed-in user sends goes from that mailbox; everything else goes from the general (common) sender.
// Both use the SMTP server of Admin > Email Settings.
public class clsUserMail : cls_Database
{
    private const string Purpose = "KSVJ.UserMail";

    // sign-in and password mails always come from the general sender
    private static readonly Regex GeneralOnly = new Regex("Login|Password|Register|Registration|Forgot", RegexOptions.IgnoreCase);

    public static bool IsEmail(string value)
    {
        try { return new MailAddress(value).Address == value; }
        catch (Exception) { return false; }
    }

    /// <summary>True when no company domain is set, or the address belongs to it.</summary>
    public static bool InDomain(string email, string domain)
    {
        return string.IsNullOrEmpty(domain) || (email ?? "").EndsWith("@" + domain, StringComparison.OrdinalIgnoreCase);
    }

    public DataRow User(int userId)
    {
        return Row(
            "SELECT LTRIM(RTRIM(ISNULL(u.Email, ''))) AS Email, ISNULL(NULLIF(u.FullName, ''), u.UserName) AS FullName, m.PasswordEnc, " +
            "HasPassword = CAST(CASE WHEN m.PasswordEnc IS NOT NULL AND m.Email = LTRIM(RTRIM(ISNULL(u.Email, ''))) THEN 1 ELSE 0 END AS bit) " +
            "FROM User_mst u LEFT JOIN tb_user_mail m ON m.UserId = u.UserId WHERE u.UserId = @Id",
            new Hashtable { { "@Id", userId } });
    }

    /// <summary>Saves the mailbox password for the address now on the user record.</summary>
    public bool SavePassword(int userId, string password)
    {
        DataRow user = User(userId);
        if (user == null) { ErrMessage = "User not found."; return false; }

        string email = (string)user["Email"];
        var mail = new clsMailStore().Saved();
        string domain = mail == null ? "" : Convert.ToString(mail["DomainName"]);
        if (!IsEmail(email)) { ErrMessage = "The user has no valid email address."; return false; }
        if (!InDomain(email, domain)) { ErrMessage = "Only @" + domain + " addresses can send mail."; return false; }

        string encrypted = Convert.ToBase64String(MachineKey.Protect(Encoding.UTF8.GetBytes(password), Purpose));
        return Run(
            "UPDATE tb_user_mail SET Email=@Email, PasswordEnc=@Pwd, UpdatedOn=GETDATE() WHERE UserId=@Id; " +
            "IF @@ROWCOUNT = 0 INSERT INTO tb_user_mail(UserId, Email, PasswordEnc) VALUES (@Id, @Email, @Pwd);",
            new Hashtable { { "@Id", userId }, { "@Email", email }, { "@Pwd", encrypted } });
    }

    public bool RemovePassword(int userId)
    {
        return Run("DELETE FROM tb_user_mail WHERE UserId=@Id", new Hashtable { { "@Id", userId } });
    }

    /// <summary>Called for every mail: swaps the general sender for the signed-in user's mailbox when they have one.</summary>
    public static void UseOwnMailbox(ref string username, ref string password, ref string fromAddress, ref string fromDisplay)
    {
        try
        {
            HttpContext ctx = HttpContext.Current;
            if (ctx == null || ctx.Session == null || ctx.Items["mail.general"] != null) return;
            if (GeneralOnly.IsMatch(ctx.Request.AppRelativeCurrentExecutionFilePath ?? "")) return;
            // only the site's own general account is replaced, never an account a caller chose on purpose
            if (!string.Equals(username, ConfigurationManager.AppSettings["SMTP_Username"], StringComparison.OrdinalIgnoreCase)) return;

            int userId;
            string member = Convert.ToString(ctx.Session["MemberId"]);
            if (!int.TryParse(Convert.ToString(ctx.Session["UserId"]), out userId) || userId <= 0) return;
            if (member.Length > 0 && member != "0") return;

            var store = new clsUserMail();
            DataRow user = store.User(userId);
            if (user == null || !(bool)user["HasPassword"]) return;

            string email = (string)user["Email"];
            var mail = new clsMailStore().Saved();
            if (mail != null && !InDomain(email, Convert.ToString(mail["DomainName"]))) return;

            password = Encoding.UTF8.GetString(MachineKey.Unprotect(Convert.FromBase64String((string)user["PasswordEnc"]), Purpose));
            username = email;
            fromAddress = email;
            fromDisplay = Convert.ToString(user["FullName"]);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceWarning("Own mailbox: " + ex.Message);     // the general sender is used
        }
    }

    private DataRow Row(string sql, Hashtable values)
    {
        try
        {
            DataSet ds = new DataSet();
            if (!GetDataSet(ref ds, sql, values)) return null;
            return ds.Tables[0].Rows.Count == 0 ? null : ds.Tables[0].Rows[0];
        }
        finally { CloseDatabase(); }
    }

    private bool Run(string sql, Hashtable values)
    {
        try { return Execute(sql, values); }
        finally { CloseDatabase(); }
    }
}
