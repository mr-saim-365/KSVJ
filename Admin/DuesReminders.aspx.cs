using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.UI;
using System.Web.UI.WebControls;

// Dues Reminders (Setup -> Member -> Dues Reminders): active members with unpaid monthly fee; the chosen ones get a reminder email.
// Page -> clsMemberReminder -> sp_tb_member_reminder_* (SQL\dues_reminder.sql).
// Staff only, and only for a role that has the "Dues Reminders" menu entry (checked on every request, not only in the menu).
public partial class Admin_DuesReminders : System.Web.UI.Page
{
    protected const int MaxPerSend = 20;        // one click; the mails go out one after the other while the page waits
    private const int MaxListed = 1000;       // the live search only finds members that are in the list
    private const int MaxSeconds = 180;         // stop before the request times out (executionTimeout 300)

    private HashSet<string> _waiting;           // members with an online payment that is not approved yet

    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private bool IsMember => !string.IsNullOrEmpty(Session["MemberId"]?.ToString()) && Session["MemberId"].ToString() != "0";

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsMember || !RoleMayOpen())
        {
            Session["AccessDeniedMsg"] = "You do not have access to that page.";
            Response.Redirect("Dashboard.aspx", true);
            return;
        }

        pnlTest.Visible = !clsMemberReminder.IsLive;
        pnlLive.Visible = clsMemberReminder.IsLive;

        if (IsPostBack) return;

        txtTestTo.Text = Convert.ToString(Session["UserEmailId"]).Trim();
        BindFamilies();
        BindMembers();
        BindLog();
    }

    // DataTables (class dt-grid: paging and the live search of Site.master) needs a real <thead>, and cannot read the "no member" row
    protected void Page_PreRender(object sender, EventArgs e)
    {
        bool rows = gvMembers.Rows.Count > 0;
        gvMembers.CssClass = "table table-hover align-middle" + (rows ? " dt-grid" : "");
        if (rows) gvMembers.HeaderRow.TableSection = TableRowSection.TableHeader;
    }

    private bool RoleMayOpen()
    {
        var role = new clsRoleType { RoleId = Convert.ToString(Session["RoleId"]), CompanyID = CurrentCompanyId };
        var ds = new DataSet();
        if (!role.GetRole(ref ds) || ds.Tables.Count == 0) return false;

        foreach (DataRow r in ds.Tables[0].Rows)
            if (string.Equals(Convert.ToString(r["ForMenu"]).Trim(), "DuesReminders.aspx", StringComparison.OrdinalIgnoreCase))
                return true;

        return false;
    }

    private void BindFamilies()
    {
        ddlFamily.Items.Clear();
        ddlFamily.Items.Add(new ListItem("All families", ""));

        var obj = new clsmembers { CompanyID = CurrentCompanyId };
        var ds = new DataSet();
        if (!obj.SearchFamilyName(ref ds) || ds.Tables.Count == 0) return;

        ds.Tables[0].DefaultView.Sort = "FamilyName ASC";
        foreach (DataRowView r in ds.Tables[0].DefaultView)
            ddlFamily.Items.Add(new ListItem(Convert.ToString(r["FamilyName"]), Convert.ToString(r["FamilyID"])));
    }

    // "" = can be sent now, otherwise why not: noemail / waiting / recent
    private string Block(DataRow r)
    {
        if (!clsMemberReminder.ValidEmail(Convert.ToString(r["EmailID"]))) return "noemail";
        if (_waiting != null && _waiting.Contains(Convert.ToString(r["memberId"]))) return "waiting";
        if (r["LastReminderOn"] != DBNull.Value &&
            Convert.ToDateTime(r["LastReminderOn"]) >= DateTime.Now.AddDays(-clsMemberReminder.DaysBetween)) return "recent";
        return "";
    }

    private void BindMembers()
    {
        var obj = new clsMemberReminder { CompanyId = CurrentCompanyId };
        var ds = new DataSet();

        if (!obj.LoadMembers(0, ref ds) || ds.Tables.Count == 0)
        {
            Message("danger", "Could not load the members. " + obj.ErrMessage);
            btnSend.Visible = false;
            return;
        }

        _waiting = obj.WaitingPayments();
        if (_waiting == null) Message("warning", obj.ErrMessage);
        btnSend.Visible = _waiting != null;

        int months = int.Parse(ddlMonths.SelectedValue, CultureInfo.InvariantCulture);
        string family = ddlFamily.SelectedValue, show = ddlShow.SelectedValue;
        DataTable all = ds.Tables[0], list = all.Clone();
        int found = 0;
        decimal total = 0;

        foreach (DataRow r in all.Rows)
        {
            if (family != "" && Convert.ToString(r["FamilyID"]) != family) continue;
            if (months > 0 && Convert.ToInt32(r["MonthsDue"]) < months) continue;

            string block = Block(r);
            if (show == "ready" && block != "") continue;
            if (show == "noemail" && block != "noemail") continue;

            found++;
            total += Convert.ToDecimal(r["Dues"]);
            if (found <= MaxListed) list.ImportRow(r);
        }

        gvMembers.DataSource = list;
        gvMembers.DataBind();

        litCount.Text = found + " member(s), dues Rs. " + total.ToString("N0", CultureInfo.InvariantCulture) +
                        (found > MaxListed ? " - the " + MaxListed + " with the highest dues are shown" : "");
    }

    private void BindLog()
    {
        var obj = new clsMemberReminder { CompanyId = CurrentCompanyId };
        var ds = new DataSet();

        if (!obj.LoadLog(ref ds) || ds.Tables.Count == 0)
        {
            Message("danger", "Could not load the sent reminders. " + obj.ErrMessage);
            return;
        }

        gvLog.DataSource = ds.Tables[0];
        gvLog.DataBind();
    }

    protected void btnSearch_Click(object sender, EventArgs e)
    {
        BindMembers();
    }

    protected void btnSend_Click(object sender, EventArgs e)
    {
        var ids = new List<int>();
        foreach (GridViewRow row in gvMembers.Rows)
        {
            var chk = (CheckBox)row.FindControl("chk");
            if (chk != null && chk.Checked) ids.Add(Convert.ToInt32(gvMembers.DataKeys[row.RowIndex].Value));
        }

        if (ids.Count == 0) { Message("warning", "Select at least one member."); return; }
        if (ids.Count > MaxPerSend) { Message("warning", "Select up to " + MaxPerSend + " members at a time."); return; }

        if (clsMemberReminder.IsLive) SendLive(ids);
        else SendTest(ids);

        BindMembers();
        BindLog();
    }

    private void SendLive(List<int> ids)
    {
        var obj = new clsMemberReminder { CompanyId = CurrentCompanyId };

        // checked again now: a payment may have come in since the list was loaded
        HashSet<string> waiting = obj.WaitingPayments();
        if (waiting == null) { Message("danger", "Nothing was sent. " + obj.ErrMessage); return; }

        string user = Convert.ToString(Session["UserName"]);
        var problems = new List<string>();
        var watch = Stopwatch.StartNew();
        int sent = 0, done = 0, failedInRow = 0;

        foreach (int id in ids)
        {
            if (watch.Elapsed.TotalSeconds > MaxSeconds) { problems.Add((ids.Count - done) + " not tried: the mail server is slow. Please send again."); break; }
            if (failedInRow >= 3) { problems.Add((ids.Count - done) + " not tried: the mail server refused 3 emails one after the other."); break; }
            done++;

            if (waiting.Contains(id.ToString(CultureInfo.InvariantCulture))) { problems.Add("ID " + id + ": online payment waiting for approval"); continue; }

            bool failed;
            string reason = obj.SendToMember(id, user, out failed);
            failedInRow = failed ? failedInRow + 1 : 0;

            if (reason == "") sent++;
            else problems.Add("ID " + id + ": " + reason);
        }

        Result(sent + " reminder(s) sent to members.", problems);
    }

    private void SendTest(List<int> ids)
    {
        string to = txtTestTo.Text.Trim();
        if (!clsMemberReminder.ValidEmail(to)) { Message("warning", "Type one valid test address first."); return; }

        var obj = new clsMemberReminder { CompanyId = CurrentCompanyId };
        var problems = new List<string>();
        int sent = 0, done = 0;

        foreach (int id in ids.Take(3))     // enough to check the email
        {
            done++;
            DataRow member = LoadOne(id);
            string reason = member == null ? "no dues any more" : obj.SendTest(member, to);
            if (reason == "") sent++;
            else problems.Add("ID " + id + ": " + reason);
        }

        if (ids.Count > done) problems.Add("Test mode sends only the first 3 of the selected members.");
        Result(sent + " test email(s) sent to " + to + ". No member was emailed.", problems);
    }

    private DataRow LoadOne(int memberId)
    {
        if (memberId <= 0) return null;
        var obj = new clsMemberReminder { CompanyId = CurrentCompanyId };
        var ds = new DataSet();
        return obj.LoadMembers(memberId, ref ds) && ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0 ? ds.Tables[0].Rows[0] : null;
    }

    protected void gvMembers_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;
        DataRow r = ((DataRowView)e.Row.DataItem).Row;
        string block = Block(r);

        ((CheckBox)e.Row.FindControl("chk")).Enabled = block == "";

        ((Literal)e.Row.FindControl("litMember")).Text =
            "<a href=\"" + ResolveUrl("~/Admin/MemberFeeReceipt.aspx?id=" + r["memberId"]) + "\">" + HttpUtility.HtmlEncode(Convert.ToString(r["MemberName"])) +
            "</a><div class=\"small text-muted\">" + HttpUtility.HtmlEncode(Convert.ToString(r["MemberShipNo"])) + " &middot; ID " + r["memberId"] + "</div>";

        string css = "dr-ok", text = "Ready";
        if (block == "noemail") { css = "dr-bad"; text = "No valid email"; }
        else if (block == "waiting") { css = "dr-wait"; text = "Payment waiting for approval"; }
        else if (block == "recent") { css = "dr-wait"; text = "Reminded " + Convert.ToDateTime(r["LastReminderOn"]).ToString("dd-MMM", CultureInfo.InvariantCulture); }

        ((Literal)e.Row.FindControl("litStatus")).Text = "<span class=\"dr-st " + css + "\">" + text + "</span>";
    }

    protected void gvMembers_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName != "Preview") return;

        int id;
        DataRow r = int.TryParse(Convert.ToString(e.CommandArgument), out id) ? LoadOne(id) : null;
        if (r == null) { Message("warning", "This member has no dues any more."); return; }

        var data = new Dictionary<string, object>
        {
            { "title", "Preview: " + Convert.ToString(r["MemberName"]) + " <" + Convert.ToString(r["EmailID"]) + ">" },
            { "html", clsMemberReminder.Html(Convert.ToString(r["MemberName"]), Convert.ToString(r["MemberShipNo"]), Convert.ToDecimal(r["Dues"]), false) }
        };

        string json = new JavaScriptSerializer().Serialize(data).Replace("</", "<\\/");
        ScriptManager.RegisterStartupScript(this, GetType(), "drPreview", "window.addEventListener('load', function () { drPreview(" + json + "); });", true);
    }

    protected void gvLog_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;
        var r = (DataRowView)e.Row.DataItem;
        string st = Convert.ToString(r["Status"]);

        ((Literal)e.Row.FindControl("litResult")).Text = "<span class=\"dr-st " + (st == "Sent" ? "dr-ok" : st == "Failed" ? "dr-bad" : "dr-wait") + "\" title=\"" +
            HttpUtility.HtmlAttributeEncode(Convert.ToString(r["ErrorMessage"])) + "\">" + HttpUtility.HtmlEncode(st) + "</span>";
    }

    private void Result(string headline, List<string> problems)
    {
        litMsg.Text = "<div class=\"alert alert-" + (problems.Count == 0 ? "success" : "warning") + " py-2\"><b>" + HttpUtility.HtmlEncode(headline) + "</b>" +
                      string.Concat(problems.Select(p => "<div class=\"small\">" + HttpUtility.HtmlEncode(p) + "</div>")) + "</div>";
    }

    // added to what is already shown, so a later problem does not hide the result of a send
    private void Message(string kind, string text)
    {
        litMsg.Text += "<div class=\"alert alert-" + kind + " py-2\">" + HttpUtility.HtmlEncode(text) + "</div>";
    }
}
