using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Text;

// Database Maintenance page (Admin/DbMaintenance.aspx), ported from AH Denim.
// Only fixed procedure names are executed (SQL/db_maintenance.sql) - nothing typed by the user reaches SQL:
//   sp_DbMaint_HealthCheck, sp_DbMaint_UpdateStaleStatistics, sp_DbMaint_RebuildIndexes, sp_DbMaint_LogTableSizes,
//   sp_DbMaint_RunAll, sp_DbMaint_DiskReport, sp_DbMaint_BusySessions, sp_DbMaint_RunLog_Add / _List.
// Every preview and run is written to DbMaint_RunLog. Maintenance runs long and PRINTs its progress, so this class
// opens its own connection (long command timeout, PRINT messages collected in Messages).
public class clsDbMaintenance : cls_Database
{
    public string Messages { get; private set; }

    private static readonly object RunLock = new object();
    private static bool Running;

    private static readonly string[] Procedures =
    {
        "sp_DbMaint_HealthCheck", "sp_DbMaint_UpdateStaleStatistics", "sp_DbMaint_RebuildIndexes", "sp_DbMaint_LogTableSizes",
        "sp_DbMaint_RunAll", "sp_DbMaint_DiskReport", "sp_DbMaint_BusySessions", "sp_DbMaint_RunLog_Add", "sp_DbMaint_RunLog_List"
    };

    // action -> procedure call (@DryRun added here)
    private static string ProcFor(string action, bool dryRun)
    {
        string d = dryRun ? "1" : "0";
        switch (action)
        {
            case "HEALTH": return "exec sp_DbMaint_HealthCheck";
            case "STATS": return "exec sp_DbMaint_UpdateStaleStatistics @DryRun=" + d;
            case "INDEX": return "exec sp_DbMaint_RebuildIndexes @DryRun=" + d;
            case "SIZES": return "exec sp_DbMaint_LogTableSizes";
            case "ALL": return "exec sp_DbMaint_RunAll @DryRun=" + d;
        }
        return "";
    }

    // same keys as cls_Database: blank user name = Windows login (LocalDB)
    private static SqlConnection NewConnection()
    {
        string server = ConfigurationManager.AppSettings["app_Server"] ?? "";
        string database = ConfigurationManager.AppSettings["app_Database"] ?? "";
        string user = ConfigurationManager.AppSettings["app_UserName"] ?? "";
        string password = ConfigurationManager.AppSettings["app_password"] ?? "";

        string cs = "server=" + server + ";database=" + database + ";"
                  + (string.IsNullOrWhiteSpace(user) ? "Integrated Security=True;" : "uid=" + user + ";password=" + password + ";")
                  + "Connect Timeout=60;TrustServerCertificate=True";
        return new SqlConnection(cs);
    }

    private bool Query(string sql, ref DataSet ds, int timeoutSec)
    {
        try
        {
            var msg = new StringBuilder();
            using (var cn = NewConnection())
            {
                cn.InfoMessage += (s, ev) => msg.AppendLine(ev.Message);
                cn.Open();
                using (var cmd = new SqlCommand(sql, cn) { CommandTimeout = timeoutSec })
                using (var da = new SqlDataAdapter(cmd))
                {
                    ds = new DataSet();
                    da.Fill(ds);
                }
            }
            Messages = msg.ToString().Trim();
            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
    }

    // names of the procedures not yet created on this database ("" = all there)
    public string MissingProcedures()
    {
        var ds = new DataSet();
        if (!Query("select name from sys.procedures where name like 'sp[_]DbMaint[_]%'", ref ds, 60))
            return ErrMessage;

        var found = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (DataRow r in ds.Tables[0].Rows)
            found.Add(Convert.ToString(r[0]));

        var missing = new List<string>();
        foreach (string p in Procedures)
            if (!found.Contains(p))
                missing.Add(p);

        return string.Join(", ", missing.ToArray());
    }

    // read-only: health check, or the preview (dry run) of STATS / INDEX / ALL
    public bool Preview(string action, string user, ref DataSet ds)
    {
        string sql = ProcFor(action, true);
        if (sql == "" || action == "SIZES")
        {
            ErrMessage = "Unknown action.";
            return false;
        }

        DateTime t0 = DateTime.Now;
        bool ok = Query(sql, ref ds, 600);
        LogRun(action, true, user, t0, ok, ok ? Messages : ErrMessage);
        return ok;
    }

    // index rebuilds: quiet window on the server clock 20:00 - 06:00
    public static bool InQuietWindow()
    {
        int h = DateTime.Now.Hour;
        return h >= 20 || h < 6;
    }

    // "" when an index rebuild may run now, otherwise the reason it is refused (low disk space, other users busy)
    public string RebuildBlockReason()
    {
        var ds = new DataSet();
        if (DiskReport(2, ref ds) && ds.Tables.Count > 0)
        {
            foreach (DataRow r in ds.Tables[0].Rows)
            {
                decimal freeGb = Convert.ToDecimal(r["FreeGB"]);
                decimal freePct = Convert.ToDecimal(r["FreePercent"]);
                if (freeGb < 5m || freePct < 15m)
                    return "Free disk space on " + r["Drive"] + " is low (" + freeGb.ToString("0.0") + " GB, " + freePct.ToString("0.0")
                         + "% free). A rebuild needs working space. Free some disk first.";
            }
        }

        var ds2 = new DataSet();
        if (Query("exec sp_DbMaint_BusySessions", ref ds2, 60) && ds2.Tables.Count > 0 && ds2.Tables[0].Rows.Count > 0)
        {
            int n = Convert.ToInt32(ds2.Tables[0].Rows[0][0]);
            if (n > 0)
                return n + " user session(s) are running a query or hold an open transaction on this database right now. Try again in a few minutes.";
        }
        return "";
    }

    // real run, one at a time per web application
    public bool Execute(string action, string user)
    {
        string sql = ProcFor(action, false);
        if (sql == "" || action == "HEALTH")
        {
            ErrMessage = "Unknown action.";
            return false;
        }

        if (action == "INDEX" || action == "ALL")
        {
            string why = RebuildBlockReason();
            if (why != "")
            {
                ErrMessage = "Not run: " + why;
                return false;
            }
            // never queue behind a lock for long: a table busy for 60 s makes the rebuild give up
            sql = "SET LOCK_TIMEOUT 60000; " + sql;
        }

        lock (RunLock)
        {
            if (Running)
            {
                ErrMessage = "Another maintenance run is already in progress. Wait for it to finish.";
                return false;
            }
            Running = true;
        }

        try
        {
            DateTime t0 = DateTime.Now;
            var ds = new DataSet();
            bool ok = Query(sql, ref ds, 3600);
            LogRun(action, false, user, t0, ok, ok ? Messages : ErrMessage);
            return ok;
        }
        finally
        {
            lock (RunLock) Running = false;
        }
    }

    private void LogRun(string action, bool dry, string user, DateTime t0, bool ok, string msg)
    {
        var ds = new DataSet();
        string keepErr = ErrMessage, keepMsg = Messages;

        Query("exec sp_DbMaint_RunLog_Add"
            + " @ActionName=" + modGeneral.gFixQuotes(action)
            + ",@IsDryRun=" + (dry ? "1" : "0")
            + ",@RunBy=" + modGeneral.gFixQuotes(user ?? "")
            + ",@StartedOn=" + modGeneral.gFixQuotes(t0.ToString("yyyyMMdd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture))
            + ",@DurationSec=" + ((int)(DateTime.Now - t0).TotalSeconds)
            + ",@Status=" + modGeneral.gFixQuotes(ok ? "OK" : "FAILED")
            + ",@Messages=" + modGeneral.gFixQuotes(msg ?? ""), ref ds, 60);

        ErrMessage = keepErr;
        Messages = keepMsg;
    }

    // read-only: 1 database files, 2 drive free space, 3 fragmentation summary, 4 worst 20 indexes
    public bool DiskReport(int part, ref DataSet ds)
    {
        if (part < 1 || part > 4)
        {
            ErrMessage = "Unknown report.";
            return false;
        }
        return Query("exec sp_DbMaint_DiskReport @Part=" + part, ref ds, 600);
    }

    public bool RecentRuns(ref DataSet ds)
    {
        return Query("exec sp_DbMaint_RunLog_List @Top=30", ref ds, 60);
    }
}
