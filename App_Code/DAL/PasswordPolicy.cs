using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.SessionState;

// Password strength rule + the "weak password, change it now" flow (same flow as AHDenim:
// Session["MustChangePassword"] + ForceChangePassword page + a guard on every other page).
//
//   Login.aspx.cs          : after a successful sign-in (Admin or Member) the typed password is
//                            checked with IsStrong(). Weak -> Session["MustChangePassword"] = true
//                            and the user goes to ~/ForceChangePassword.aspx instead of the dashboard.
//   Site.master / Member.master / BasePage : call RedirectIfMustChange() so every other page sends
//                            the user back to the change page until the password is changed.
//   ForceChangePassword.aspx : accepts only a password that passes IsStrong(), saves it, clears the flag.
//
// Nothing is stored in the database: the check runs on the password typed at each sign-in, so a
// user who changes to a strong password is never stopped again.
public static class PasswordPolicy
{
    public const string SessionKey = "MustChangePassword";
    public const string ChangePageUrl = "~/ForceChangePassword.aspx";
    public const int MinLength = 8;

    // Short text shown on the change page.
    public const string RuleText =
        "At least 8 characters, with an uppercase letter, a lowercase letter, a number and a special character "
        + "(for example ! @ # $ %). It must not contain your username or CNIC.";

    private static readonly HashSet<string> CommonPasswords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "password", "password1", "password123", "password1!", "password@1", "password@123", "password#123",
        "welcome@1", "qwerty@123", "abcd@1234", "abc@1234","passw0rd", "p@ssw0rd", "p@ssword", "admin", "admin123",
        "admin@123", "administrator", "welcome", "welcome1", "welcome@123", "qwerty", "qwerty123",
        "abc123", "abc@123", "12345678", "123456789", "1234567890", "11111111", "iloveyou", "letmein",
        "pakistan", "pakistan123", "pakistan@123", "karachi", "karachi123", "ksvj", "ksvj123", "ksvj@123",
        "test", "test123", "test@123", "user", "user123", "changeme"
    };

    public static bool IsStrong(string password, string userName, string cnic)
    {
        return GetProblems(password, userName, cnic).Count == 0;
    }

    // Every rule the password breaks (empty list = strong).
    public static List<string> GetProblems(string password, string userName, string cnic)
    {
        var problems = new List<string>();
        string pw = password ?? "";

        if (pw.Length < MinLength)
            problems.Add("Password must be at least " + MinLength + " characters.");

        if (!pw.Any(char.IsUpper))
            problems.Add("Password must contain an uppercase letter (A-Z).");

        if (!pw.Any(char.IsLower))
            problems.Add("Password must contain a lowercase letter (a-z).");

        if (!pw.Any(char.IsDigit))
            problems.Add("Password must contain a number (0-9).");

        if (pw.All(char.IsLetterOrDigit))
            problems.Add("Password must contain a special character (for example ! @ # $ %).");

        if (pw.Length >= 3 && pw.Distinct().Count() <= 2)
            problems.Add("Password must not repeat the same character.");

        string user = (userName ?? "").Trim();
        if (user.Length >= 3 && pw.IndexOf(user, StringComparison.OrdinalIgnoreCase) >= 0)
            problems.Add("Password must not contain your username.");

        string cnicDigits = new string((cnic ?? "").Where(char.IsDigit).ToArray());
        string pwDigits = new string(pw.Where(char.IsDigit).ToArray());
        bool hasCnicPart = false;
        for (int i = 0; i + 5 <= cnicDigits.Length && !hasCnicPart; i++)
            hasCnicPart = pwDigits.Contains(cnicDigits.Substring(i, 5));   // any 5 digits in a row from the CNIC
        if (hasCnicPart)
            problems.Add("Password must not contain your CNIC number.");

        if (CommonPasswords.Contains(pw))
            problems.Add("This password is too common. Please choose another one.");

        return problems;
    }

    // ---------------- stored flag (User_mst.MustChangePassword, see SQL/force_password_change.sql) ----------------
    // Set when someone signs in with a weak password or an administrator resets a password; cleared when the
    // user saves a strong password. It makes the change stick across sessions and fingerprint (passkey)
    // sign-in. Until the SQL script is run the column does not exist: reads return false and writes do
    // nothing, so the session check alone still works.

    public static bool GetStoredFlag(string userId)
    {
        int id;
        if (!int.TryParse(userId, out id) || id <= 0)
            return false;

        var db = new cls_Database();
        System.Data.SqlClient.SqlDataReader rs = null;

        try
        {
            var ht = new System.Collections.Hashtable();
            ht["@UserId"] = id;

            const string sql =
                "IF COL_LENGTH('dbo.User_mst', 'MustChangePassword') IS NOT NULL "
                + "EXEC sp_executesql N'SELECT CAST(ISNULL(MustChangePassword, 0) AS int) FROM dbo.User_mst WHERE UserId = @UserId', "
                + "N'@UserId int', @UserId = @UserId";

            if (!db.GetData(ref rs, sql, ht) || !rs.Read())
                return false;

            return Convert.ToInt32(rs[0]) == 1;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (rs != null) rs.Close();
            db.CloseDatabase();
        }
    }

    public static void SetStoredFlag(string userId, bool mustChange)
    {
        int id;
        if (!int.TryParse(userId, out id) || id <= 0)
            return;

        var db = new cls_Database();

        try
        {
            var ht = new System.Collections.Hashtable();
            ht["@UserId"] = id;
            ht["@Flag"] = mustChange ? 1 : 0;

            const string sql =
                "IF COL_LENGTH('dbo.User_mst', 'MustChangePassword') IS NOT NULL "
                + "EXEC sp_executesql N'UPDATE dbo.User_mst SET MustChangePassword = @Flag WHERE UserId = @UserId', "
                + "N'@UserId int, @Flag bit', @UserId = @UserId, @Flag = @Flag";

            db.Execute(sql, ht);
        }
        catch
        {
            // the flag is an extra; never break sign-in or a password change because of it
        }
        finally
        {
            db.CloseDatabase();
        }
    }

    // After a password was saved by its owner: clear the stored and session flags when it is strong.
    public static void AfterOwnPasswordSaved(HttpSessionState session, string userId, string newPassword, string userName, string cnic)
    {
        if (!IsStrong(newPassword, userName, cnic))
            return;

        SetStoredFlag(userId, false);

        if (session != null && Convert.ToString(session["UserId"]) == userId)
            session[SessionKey] = false;
    }

    public static bool MustChange(HttpSessionState session)
    {
        if (session == null)
            return false;

        object v = session[SessionKey];
        return v is bool && (bool)v;
    }

    // Called from the master pages / base page: a user who signed in with a weak password
    // is sent back to the change page from every other page.
    public static void RedirectIfMustChange(HttpContext context)
    {
        if (context == null || context.Session == null || !MustChange(context.Session))
            return;

        string path = context.Request.AppRelativeCurrentExecutionFilePath ?? "";
        if (path.Equals(ChangePageUrl, StringComparison.OrdinalIgnoreCase))
            return;

        // endResponse = true: stop here so no button handler of the requested page can run.
        context.Response.Redirect(ChangePageUrl, true);
    }
}
