using System;
using System.Data;
using System.Globalization;
using System.Text;
using System.Web;
using System.Web.UI;

// Database Maintenance (Configuration menu), ported from AH Denim: health check and disk report (read-only),
// preview then confirm for statistics / index maintenance, table size log, recent runs.
// Page -> clsDbMaintenance -> sp_DbMaint_* (SQL/db_maintenance.sql). Admin only (menu roles of Fiscal Year).
public partial class Admin_DbMaintenance : System.Web.UI.Page
{
    private const int MaxRows = 200;
    private bool IsMember => !string.IsNullOrEmpty(Session["MemberId"]?.ToString()) && Session["MemberId"].ToString() != "0";
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsMember)
        {
            Response.Redirect("Dashboard.aspx");
            return;
        }

        if (IsPostBack)
            return;

        string miss = new clsDbMaintenance().MissingProcedures();
        if (miss != "")
            litResult.Text = Err("Missing on this database: " + miss + ". Run SQL/db_maintenance.sql first; maintenance actions are unavailable.");

        ShowLog();
    }

    // inside the quiet window (20:00 - 06:00) typing REBUILD is enough; during working hours REBUILD NOW
    private static string RequiredPhrase()
    {
        return clsDbMaintenance.InQuietWindow() ? "REBUILD" : "REBUILD NOW";
    }

    private string CurrentUser()
    {
        string u = Session["UserName"]?.ToString() ?? "";
        if (u == "") u = Session["UserId"]?.ToString() ?? "";
        return u;
    }

    private static string Err(string text)
    {
        return "<div class='dm-err'>" + HttpUtility.HtmlEncode(text ?? "") + "</div>";
    }

    private static string Ok(string text)
    {
        return "<div class='dm-ok'>" + HttpUtility.HtmlEncode(text ?? "") + "</div>";
    }

    private static string Sub(string text)
    {
        return "<div class='dm-sub'>" + HttpUtility.HtmlEncode(text) + "</div>";
    }

    private static string Msgs(string text)
    {
        return string.IsNullOrEmpty(text) ? "" : "<pre class='dm-msgs'>" + HttpUtility.HtmlEncode(text) + "</pre>";
    }

    private void ShowLog()
    {
        var m = new clsDbMaintenance();
        var ds = new DataSet();

        if (m.RecentRuns(ref ds) && ds.Tables.Count > 0)
            litLog.Text = ds.Tables[0].Rows.Count == 0 ? "<div class='text-muted small'>No runs yet.</div>" : TableHtml(ds.Tables[0]);
        else
            litLog.Text = Err(m.ErrMessage);
    }

    private void HideConfirm()
    {
        divConfirm.Visible = false;
        hfAction.Value = "";
    }

    private void DoPreview(string action, string title, bool confirmable)
    {
        Server.ScriptTimeout = 900;
        HideConfirm();

        var m = new clsDbMaintenance();
        var ds = new DataSet();
        var sb = new StringBuilder(Sub(title));

        if (!m.Preview(action, CurrentUser(), ref ds))
        {
            litResult.Text = sb + Err(m.ErrMessage);
            ShowLog();
            return;
        }

        bool any = false;
        foreach (DataTable dt in ds.Tables)
        {
            if (dt.Rows.Count == 0) continue;
            any = true;
            sb.Append(TableHtml(dt));
        }
        sb.Append(Msgs(m.Messages));
        if (!any) sb.Append(Ok("Nothing needs attention."));

        if (confirmable && any)
        {
            hfAction.Value = action;
            chkConfirm.Checked = false;
            txtPhrase.Text = "";
            divConfirm.Visible = true;

            // statistics = light (blue); index rebuild / full = locks tables (red, typed phrase)
            if (action == "STATS")
            {
                divConfirm.Attributes["class"] = "dm-confirm";
                btnRun.CssClass = "btn btn-primary btn-sm";
                divPhrase.Visible = false;
            }
            else
            {
                divConfirm.Attributes["class"] = "dm-confirm danger";
                btnRun.CssClass = "btn btn-danger btn-sm";
                divPhrase.Visible = true;
                lblPhrase.Text = "Index rebuild locks tables. Type " + RequiredPhrase() + " to allow: ";

                string why = m.RebuildBlockReason();
                if (why != "")
                    sb.Append(Err("Warning - a run would be refused right now: " + why));
            }
        }

        litResult.Text = sb.ToString();
        ShowLog();
    }

    protected void btnHealth_Click(object sender, EventArgs e)
    {
        DoPreview("HEALTH", "Health check", false);
    }

    protected void btnDisk_Click(object sender, EventArgs e)
    {
        Server.ScriptTimeout = 900;
        HideConfirm();

        var m = new clsDbMaintenance();
        var sb = new StringBuilder();
        string[] titles = { "", "Database files (size, used, free, auto-growth)", "Drive free space", "Index fragmentation summary", "Most fragmented indexes (top 20)" };

        for (int part = 1; part <= 4; part++)
        {
            var ds = new DataSet();
            sb.Append(Sub(titles[part]));

            if (m.DiskReport(part, ref ds) && ds.Tables.Count > 0)
                sb.Append(ds.Tables[0].Rows.Count == 0 ? Ok("Nothing to report.") : TableHtml(ds.Tables[0]));
            else if (part == 2)
                sb.Append(Err("Drive information not available (the database login lacks VIEW SERVER STATE)."));
            else
                sb.Append(Err(m.ErrMessage));
        }

        litResult.Text = sb.ToString();
        ShowLog();
    }

    protected void btnPrevStats_Click(object sender, EventArgs e)
    {
        DoPreview("STATS", "Preview - statistics that would be updated", true);
    }

    protected void btnPrevIndex_Click(object sender, EventArgs e)
    {
        DoPreview("INDEX", "Preview - indexes that would be reorganized / rebuilt", true);
    }

    protected void btnPrevAll_Click(object sender, EventArgs e)
    {
        DoPreview("ALL", "Preview - full maintenance (statistics + indexes + size log)", true);
    }

    protected void btnSizes_Click(object sender, EventArgs e)
    {
        HideConfirm();
        var m = new clsDbMaintenance();

        litResult.Text = m.Execute("SIZES", CurrentUser()) ? Ok("Table sizes logged for today.") + Msgs(m.Messages) : Err(m.ErrMessage);
        ShowLog();
    }

    protected void btnRun_Click(object sender, EventArgs e)
    {
        string action = hfAction.Value;
        divConfirm.Visible = false;

        if (!chkConfirm.Checked || (action != "STATS" && action != "INDEX" && action != "ALL"))
        {
            litResult.Text = Err("Nothing run: preview first and tick the confirmation.");
            ShowLog();
            return;
        }

        if (action != "STATS" && txtPhrase.Text.Trim().ToUpperInvariant() != RequiredPhrase())
        {
            litResult.Text = Err("Nothing run: type " + RequiredPhrase() + " exactly to allow an index rebuild.");
            ShowLog();
            return;
        }

        hfAction.Value = "";
        Server.ScriptTimeout = 3600;

        var m = new clsDbMaintenance();
        if (m.Execute(action, CurrentUser()))
        {
            litResult.Text = Ok("Maintenance (" + action + ") completed.") + Msgs(m.Messages);
            Toast("success", "Maintenance (" + action + ") completed.");
        }
        else
        {
            litResult.Text = Err(m.ErrMessage);
            Toast("error", m.ErrMessage);
        }
        ShowLog();
    }

    private static string TableHtml(DataTable dt)
    {
        var sb = new StringBuilder("<table class='dm'><thead><tr>");
        foreach (DataColumn c in dt.Columns)
            sb.Append("<th>").Append(HttpUtility.HtmlEncode(c.ColumnName)).Append("</th>");
        sb.Append("</tr></thead><tbody>");

        int n = 0;
        foreach (DataRow r in dt.Rows)
        {
            if (++n > MaxRows)
            {
                sb.Append("<tr><td colspan='").Append(dt.Columns.Count).Append("'>... ")
                  .Append(dt.Rows.Count - MaxRows).Append(" more rows not shown</td></tr>");
                break;
            }

            sb.Append("<tr>");
            foreach (DataColumn c in dt.Columns)
            {
                object v = r[c];
                string s = "", cls = "";
                if (v != DBNull.Value)
                {
                    if (v is decimal || v is double || v is float)
                    {
                        s = Convert.ToDouble(v).ToString("#,##0.00", Inv);
                        cls = " class='num'";
                    }
                    else if (v is int || v is long || v is short || v is byte)
                    {
                        s = Convert.ToString(v, Inv);
                        cls = " class='num'";
                    }
                    else if (v is DateTime)
                        s = ((DateTime)v).ToString("dd-MMM-yyyy HH:mm", Inv);
                    else
                        s = Convert.ToString(v);
                }
                sb.Append("<td").Append(cls).Append(">").Append(HttpUtility.HtmlEncode(s)).Append("</td>");
            }
            sb.Append("</tr>");
        }

        return sb.Append("</tbody></table>").ToString();
    }

    private void Toast(string kind, string message)
    {
        string script = "toastr." + kind + "('" + HttpUtility.JavaScriptStringEncode(message) + "');";
        ScriptManager.RegisterStartupScript(this, GetType(), "toast_" + Guid.NewGuid(), script, true);
    }
}
