using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Security;
using System.Web.SessionState;
using System.Web.UI;

// Admin > Email Settings, Who's Online, Performance Monitor (super users only).
// Tables: SQL\admin_tools.sql. Module registered in Web.config (<add name="AdminTools" .../>).

/// <summary>Base of the super-user admin pages.</summary>
public class SuperUserPage : Page
{
    public static bool IsSuperUser(HttpSessionState session)
    {
        string flag = session == null ? "" : Convert.ToString(session["IsAdmin"]);
        return flag == "1" || string.Equals(flag, "true", StringComparison.OrdinalIgnoreCase);
    }

    protected override void OnInit(EventArgs e)
    {
        // checked on every request, postbacks included
        if (!IsSuperUser(Session)) Response.Redirect("~/Admin/Dashboard.aspx", true);
        base.OnInit(e);
    }

    protected void Toast(string kind, string message)
    {
        string script = "toastr." + kind + "('" + HttpUtility.JavaScriptStringEncode(message) + "');";
        ScriptManager.RegisterStartupScript(this, GetType(), "toast_" + Guid.NewGuid(), script, true);
    }
}

/// <summary>
/// The sender saved on the screen replaces the SMTP_* values of Web.config in memory, so every part of the
/// site that reads them uses it. Web.config itself is never written; without a saved row it applies as before.
/// </summary>
public class clsMailStore : cls_Database
{
    private static readonly string[] Keys = { "SMTP_Host", "SMTP_Port", "SMTP_Username", "SMTP_Password", "SMTP_From" };
    private static Dictionary<string, string> _fromConfig;
    private static readonly object Gate = new object();
    private const string Purpose = "KSVJ.MailSettings";

    private static void KeepConfig()
    {
        lock (Gate)
            if (_fromConfig == null)
                _fromConfig = Keys.ToDictionary(k => k, k => ConfigurationManager.AppSettings[k] ?? "");
    }

    public DataRow Saved()
    {
        try
        {
            DataSet ds = new DataSet();
            if (!GetDataSet(ref ds, "SELECT * FROM tb_mail_settings WHERE Id = 1", new Hashtable())) return null;
            return ds.Tables[0].Rows.Count == 0 ? null : ds.Tables[0].Rows[0];
        }
        finally { CloseDatabase(); }
    }

    public void Apply()
    {
        KeepConfig();
        DataRow row = Saved();
        if (row == null)
        {
            foreach (string key in Keys) ConfigurationManager.AppSettings[key] = _fromConfig[key];
            return;
        }

        string password = Encoding.UTF8.GetString(MachineKey.Unprotect(Convert.FromBase64String((string)row["PasswordEnc"]), Purpose));
        ConfigurationManager.AppSettings["SMTP_Host"] = (string)row["Host"];
        ConfigurationManager.AppSettings["SMTP_Port"] = Convert.ToString(row["Port"]);
        ConfigurationManager.AppSettings["SMTP_Username"] = (string)row["Username"];
        ConfigurationManager.AppSettings["SMTP_Password"] = password;
        ConfigurationManager.AppSettings["SMTP_From"] = (string)row["FromEmail"];
    }

    public bool Save(string host, int port, string username, string password, string fromEmail, string domain, int userId)
    {
        KeepConfig();
        DataRow old = Saved();
        string encrypted;

        if (password.Length > 0)
            encrypted = Convert.ToBase64String(MachineKey.Protect(Encoding.UTF8.GetBytes(password), Purpose));
        else if (old != null && string.Equals((string)old["Username"], username, StringComparison.OrdinalIgnoreCase))
            encrypted = (string)old["PasswordEnc"];
        else if (old == null && string.Equals(_fromConfig["SMTP_Username"], username, StringComparison.OrdinalIgnoreCase))
            encrypted = Convert.ToBase64String(MachineKey.Protect(Encoding.UTF8.GetBytes(_fromConfig["SMTP_Password"]), Purpose));
        else
        {
            ErrMessage = "Enter the password for this user name.";
            return false;
        }

        try
        {
            if (!Execute(
                    "UPDATE tb_mail_settings SET Host=@Host, Port=@Port, Username=@User, PasswordEnc=@Pwd, FromEmail=@From, DomainName=@Domain, UpdatedBy=@By, UpdatedOn=GETDATE() WHERE Id=1; " +
                    "IF @@ROWCOUNT = 0 INSERT INTO tb_mail_settings(Id, Host, Port, Username, PasswordEnc, FromEmail, DomainName, UpdatedBy) VALUES (1, @Host, @Port, @User, @Pwd, @From, @Domain, @By);",
                    new Hashtable { { "@Host", host }, { "@Port", port }, { "@User", username }, { "@Pwd", encrypted }, { "@From", fromEmail }, { "@Domain", domain }, { "@By", userId } }))
                return false;
        }
        finally { CloseDatabase(); }

        Apply();
        return true;
    }

    /// <summary>Back to the Web.config values.</summary>
    public bool Remove()
    {
        try { if (!Execute("DELETE FROM tb_mail_settings", new Hashtable())) return false; }
        finally { CloseDatabase(); }
        Apply();
        return true;
    }
}

public class OnlineEntry
{
    public string SessionKey { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; }
    public string FullName { get; set; }
    public string RoleName { get; set; }
    public string BranchName { get; set; }
    public string IpAddress { get; set; }
    public string Computer { get; set; }
    public string Browser { get; set; }
    public string Page { get; set; }
    public int Pages { get; set; }
    public DateTime SignedInAt { get; set; }
    public DateTime LastSeenAt { get; set; }
    public DateTime SavedAt { get; set; }
    public bool SignOutRequested { get; set; }
    public string DeviceKey { get; set; }
    public int IdleMinutes { get { return (int)(DateTime.Now - LastSeenAt).TotalMinutes; } }
}

/// <summary>Signed-in sessions (in memory) and their history (tb_signin_history).</summary>
public class clsSignIns : cls_Database
{
    public static readonly ConcurrentDictionary<string, OnlineEntry> Online = new ConcurrentDictionary<string, OnlineEntry>();

    private static readonly object StartGate = new object();
    private static bool _started;

    // sign-ins left open by the previous run of the website ended when it stopped (sessions are in memory)
    private static void CloseLeftOpen()
    {
        lock (StartGate)
        {
            if (_started) return;
            _started = true;
            new clsSignIns().Write(
                "UPDATE tb_signin_history SET SignedOutAt = ISNULL(LastActivity, SignedInAt), EndReason = 'Website restarted' WHERE SignedOutAt IS NULL",
                new Hashtable());
        }
    }

    public static void Touch(string key, int userId, string userName, HttpRequest request, string page)
    {
        CloseLeftOpen();

        OnlineEntry entry;
        if (Online.TryGetValue(key, out entry) && entry.UserId != userId) End(key, "Signed out");

        bool added = false;
        entry = Online.GetOrAdd(key, k =>
        {
            added = true;
            string ip = request.UserHostAddress ?? "";
            if (ip == "::1") ip = "127.0.0.1";
            HttpCookie device = request.Cookies[DeviceCookie];
            return new OnlineEntry
            {
                DeviceKey = device == null ? "" : device.Value,
                SessionKey = k, UserId = userId, UserName = userName, IpAddress = ip, Browser = ShortBrowser(request.UserAgent),
                Computer = ip == "127.0.0.1" ? Environment.MachineName : "", SignedInAt = DateTime.Now, SavedAt = DateTime.Now
            };
        });

        entry.LastSeenAt = DateTime.Now;
        if (page != null) { entry.Page = page.Replace("~/Admin/", "").Replace("~/", "").Replace(".aspx", ""); entry.Pages++; }

        if (added)
        {
            new clsSignIns().Describe(entry);
            new clsSignIns().Write(
                "INSERT INTO tb_signin_history(SessionKey, UserId, UserName, IpAddress, Browser, Computer, SignedInAt, LastActivity, Pages) VALUES (@Key, @User, @Name, @Ip, @Browser, @Computer, @At, @At, @Pages)",
                new Hashtable { { "@Key", key }, { "@User", userId }, { "@Name", userName }, { "@Ip", entry.IpAddress }, { "@Browser", entry.Browser },
                                { "@Computer", entry.Computer }, { "@At", entry.SignedInAt }, { "@Pages", entry.Pages } });
            if (entry.Computer.Length == 0) FindComputer(entry);
        }
        else if ((DateTime.Now - entry.SavedAt).TotalMinutes >= 2)
        {
            entry.SavedAt = DateTime.Now;
            new clsSignIns().Write("UPDATE tb_signin_history SET LastActivity = @At, Pages = @Pages WHERE SessionKey = @Key AND SignedOutAt IS NULL",
                new Hashtable { { "@Key", key }, { "@At", entry.LastSeenAt }, { "@Pages", entry.Pages } });
        }
    }

    private const string DeviceCookie = "DeviceKey";

    /// <summary>
    /// One sign-in per user; call after the password (or passkey) is verified.
    /// False = the user is signed in on another computer or browser; where says which.
    /// The same browser (closed and opened again) replaces its old sign-in; it is known by a cookie, not by IP,
    /// because a whole office can share one address. Switched off by appSettings SingleLoginPerUser = false.
    /// </summary>
    public static bool CanSignIn(HttpContext ctx, int userId, out string where)
    {
        where = "";
        try
        {
            if (string.Equals(System.Configuration.ConfigurationManager.AppSettings["SingleLoginPerUser"], "false", StringComparison.OrdinalIgnoreCase)) return true;

            HttpCookie cookie = ctx.Request.Cookies[DeviceCookie];
            string device = cookie == null ? "" : cookie.Value;
            if (string.IsNullOrEmpty(device))
            {
                device = Guid.NewGuid().ToString("N");
                ctx.Response.Cookies.Add(new HttpCookie(DeviceCookie, device) { HttpOnly = true, Expires = DateTime.Now.AddYears(1) });
            }

            DateTime alive = DateTime.Now.AddMinutes(-ctx.Session.Timeout);
            foreach (var pair in Online.ToArray())
            {
                OnlineEntry other = pair.Value;
                if (other.UserId != userId || pair.Key == ctx.Session.SessionID || other.SignOutRequested || other.LastSeenAt < alive) continue;

                if (other.DeviceKey == device) { End(pair.Key, "Signed in again"); continue; }

                where = (string.IsNullOrEmpty(other.Computer) ? other.IpAddress : other.Computer + ", " + other.IpAddress) +
                        ", since " + other.SignedInAt.ToString("dd-MMM HH:mm");
                return false;
            }
        }
        catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Single sign-in check: " + ex.Message); }   // never lock everybody out
        return true;
    }

    /// <summary>The message shown when a sign-in is refused.</summary>
    public static string BlockedMessage(string where)
    {
        return "This user is already signed in (" + where + "). Sign out there first, or ask the administrator to sign it out in Who's Online.";
    }

    // the network name of the user's computer, looked up in the background so no page waits for it
    private static void FindComputer(OnlineEntry entry)
    {
        System.Threading.ThreadPool.QueueUserWorkItem(state =>
        {
            try
            {
                entry.Computer = System.Net.Dns.GetHostEntry(entry.IpAddress).HostName;
                new clsSignIns().Write("UPDATE tb_signin_history SET Computer = @Computer WHERE SessionKey = @Key AND SignedOutAt IS NULL",
                    new Hashtable { { "@Key", entry.SessionKey }, { "@Computer", entry.Computer } });
            }
            catch (Exception) { /* an address without a name stays blank */ }
        });
    }

    private void Describe(OnlineEntry entry)
    {
        try
        {
            DataSet ds = new DataSet();
            if (!GetDataSet(ref ds, "SELECT u.FullName, r.RoleName, b.BranchName FROM User_mst u " +
                    "LEFT JOIN User_RoleType r ON r.RoleId = u.RoleId LEFT JOIN Company_Branches b ON b.BranchID = u.BranchId WHERE u.UserId = @User",
                    new Hashtable { { "@User", entry.UserId } }) || ds.Tables[0].Rows.Count == 0) return;
            DataRow row = ds.Tables[0].Rows[0];
            entry.FullName = Convert.ToString(row["FullName"]);
            entry.RoleName = Convert.ToString(row["RoleName"]);
            entry.BranchName = Convert.ToString(row["BranchName"]);
        }
        finally { CloseDatabase(); }
    }

    private static string ShortBrowser(string agent)
    {
        string ua = agent ?? "";
        string browser = ua.Contains("Edg/") ? "Edge" : ua.Contains("OPR/") ? "Opera" : ua.Contains("Chrome/") ? "Chrome"
            : ua.Contains("Firefox/") ? "Firefox" : ua.Contains("Safari/") ? "Safari" : "Browser";
        string os = ua.Contains("Android") ? "Android" : ua.Contains("iPhone") || ua.Contains("iPad") ? "iPhone/iPad"
            : ua.Contains("Windows") ? "Windows" : ua.Contains("Mac OS") ? "Mac" : ua.Contains("Linux") ? "Linux" : "";
        return os.Length == 0 ? browser : browser + " on " + os;
    }

    public static void End(string key, string reason)
    {
        OnlineEntry entry;
        if (!Online.TryRemove(key, out entry)) return;

        new clsSignIns().Write(
            "UPDATE tb_signin_history SET SignedOutAt = @At, EndReason = @Reason, LastActivity = @Last, Pages = @Pages WHERE SessionKey = @Key AND SignedOutAt IS NULL",
            new Hashtable { { "@Key", key }, { "@Reason", reason }, { "@At", reason == "Timed out" ? entry.LastSeenAt : DateTime.Now },
                            { "@Last", entry.LastSeenAt }, { "@Pages", entry.Pages } });
    }

    /// <summary>Drops sessions that have been idle longer than the session timeout.</summary>
    public static void Sweep(int timeoutMinutes)
    {
        foreach (var pair in Online.ToArray())
            if (pair.Value.LastSeenAt < DateTime.Now.AddMinutes(-timeoutMinutes)) End(pair.Key, "Timed out");
    }

    /// <summary>Sign-ins from a date up to (not including) another, newest first, at most 1000.</summary>
    public bool History(ref DataSet ds, DateTime from, DateTime toExclusive, string search, bool showDeleted)
    {
        CloseLeftOpen();
        try
        {
            string like = "%" + (search ?? "").Trim().Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
            return GetDataSet(ref ds,
                "SELECT TOP 1000 h.SignInId, h.UserId, h.UserName, u.FullName, r.RoleName, b.BranchName, h.IpAddress, h.Computer, h.Browser, " +
                "h.SignedInAt, h.LastActivity, h.SignedOutAt, h.EndReason, h.Pages, h.IsDeleted, h.DeletedOn, h.DeletedBy " +
                "FROM tb_signin_history h LEFT JOIN User_mst u ON u.UserId = h.UserId " +
                "LEFT JOIN User_RoleType r ON r.RoleId = u.RoleId LEFT JOIN Company_Branches b ON b.BranchID = u.BranchId " +
                "WHERE h.SignedInAt >= @From AND h.SignedInAt < @To AND (@Deleted = 1 OR h.IsDeleted = 0) " +
                "AND (@Like = '%%' OR h.UserName LIKE @Like OR u.FullName LIKE @Like OR h.IpAddress LIKE @Like OR h.Computer LIKE @Like) " +
                "ORDER BY h.SignInId DESC",
                new Hashtable { { "@From", from }, { "@To", toExclusive }, { "@Deleted", showDeleted ? 1 : 0 }, { "@Like", like } });
        }
        finally { CloseDatabase(); }
    }

    /// <summary>Hides (soft delete) or restores one history record.</summary>
    public static void SetDeleted(long id, bool deleted, string by)
    {
        new clsSignIns().Write(deleted
                ? "UPDATE tb_signin_history SET IsDeleted = 1, DeletedOn = GETDATE(), DeletedBy = @By WHERE SignInId = @Id AND IsDeleted = 0"
                : "UPDATE tb_signin_history SET IsDeleted = 0, DeletedOn = NULL, DeletedBy = NULL WHERE SignInId = @Id AND IsDeleted = 1",
            deleted ? new Hashtable { { "@Id", id }, { "@By", by ?? "" } } : new Hashtable { { "@Id", id } });
    }

    private void Write(string sql, Hashtable values)
    {
        try { Execute(sql, values); }        // tracking must never stop a request
        finally { CloseDatabase(); }
    }
}
public class PageStat
{
    public string Page { get; set; }
    public int Hits { get; set; }
    public long TotalMs { get; set; }
    public long MaxMs { get; set; }
    public int Slow { get; set; }
    public DateTime LastAt { get; set; }
    public long AverageMs { get { return Hits == 0 ? 0 : TotalMs / Hits; } }
}

/// <summary>Server time per page since the site started (or the last reset). In memory only.</summary>
public static class PerfStats
{
    public const int SlowMs = 2000;
    private static readonly ConcurrentDictionary<string, PageStat> Pages = new ConcurrentDictionary<string, PageStat>(StringComparer.OrdinalIgnoreCase);
    public static DateTime Since = DateTime.Now;

    public static void Add(string page, long ms)
    {
        if (Pages.Count > 500) return;
        PageStat stat = Pages.GetOrAdd(page, p => new PageStat { Page = p });
        lock (stat)
        {
            stat.Hits++;
            stat.TotalMs += ms;
            if (ms > stat.MaxMs) stat.MaxMs = ms;
            if (ms >= SlowMs) stat.Slow++;
            stat.LastAt = DateTime.Now;
        }
    }

    public static List<PageStat> List() { return Pages.Values.OrderByDescending(p => p.AverageMs).ToList(); }

    public static void Reset() { Pages.Clear(); Since = DateTime.Now; }
}

/// <summary>Feeds Who's Online and the Performance Monitor. Any failure here is swallowed: the site goes on.</summary>
public class AdminToolsModule : IHttpModule
{
    private static bool _mailApplied;

    public void Init(HttpApplication app)
    {
        app.BeginRequest += (s, e) => ((HttpApplication)s).Context.Items["perf.start"] = System.Diagnostics.Stopwatch.StartNew();
        app.PostAcquireRequestState += OnState;
        app.EndRequest += OnEnd;

        if (!_mailApplied)
        {
            _mailApplied = true;
            try { new clsMailStore().Apply(); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Mail settings: " + ex.Message); }
        }
    }

    public void Dispose() { }

    private static void OnState(object sender, EventArgs e)
    {
        HttpContext ctx = ((HttpApplication)sender).Context;
        HttpSessionState session = ctx.Session;
        if (session == null) return;

        try
        {
            string key = session.SessionID;
            OnlineEntry entry;

            if (clsSignIns.Online.TryGetValue(key, out entry) && entry.SignOutRequested)
            {
                clsSignIns.End(key, "Signed out by admin");
                session.Clear();
                session.Abandon();
                FormsAuthentication.SignOut();
                if (ctx.Handler is Page) ctx.Response.Redirect("~/Login.aspx", false);
                else ctx.Response.StatusCode = 401;
                ctx.ApplicationInstance.CompleteRequest();
                return;
            }

            ctx.Items["signin.session"] = session;
            Note(ctx, session);
        }
        catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Sign-in tracking: " + ex.Message); }
    }

    private static void Note(HttpContext ctx, HttpSessionState session)
    {
        int userId;
        if (!int.TryParse(Convert.ToString(session["UserId"]), out userId) || userId <= 0) return;

        var page = ctx.Handler as Page;
        clsSignIns.Touch(session.SessionID, userId, Convert.ToString(session["UserName"]), ctx.Request,
            page == null ? null : page.AppRelativeVirtualPath);
    }

    private static void OnEnd(object sender, EventArgs e)
    {
        HttpContext ctx = ((HttpApplication)sender).Context;

        // a logout cleared the user (checked here: a redirect skips the after-page events)
        var session = ctx.Items["signin.session"] as HttpSessionState;
        if (session != null)
        {
            try { if (Convert.ToString(session["UserId"]).Length == 0) clsSignIns.End(session.SessionID, "Signed out"); }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Sign-in tracking: " + ex.Message); }
        }

        var clock = ctx.Items["perf.start"] as System.Diagnostics.Stopwatch;
        if (clock == null) return;

        var page = ctx.Handler as Page;
        string path = page != null ? page.AppRelativeVirtualPath : ctx.Request.AppRelativeCurrentExecutionFilePath;
        if (path != null && (page != null || path.EndsWith(".ashx", StringComparison.OrdinalIgnoreCase)))
            PerfStats.Add(path, clock.ElapsedMilliseconds);
    }
}
