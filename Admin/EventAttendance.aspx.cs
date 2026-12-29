using System;
using System.Data;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

// Attendance of one event (?id=): scan the member QR / type CNIC, membership no or name,
// see who is present and who is absent, download either list.
public partial class Admin_EventAttendance : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string CurrentUserId => Session["UserId"]?.ToString();
    private bool IsMember => !string.IsNullOrEmpty(Session["MemberId"]?.ToString()) && Session["MemberId"].ToString() != "0";

    private int EventId;
    private DataRow Ev;

    private bool ShowAbsent
    {
        get { return ViewState["ShowAbsent"] != null && (bool)ViewState["ShowAbsent"]; }
        set { ViewState["ShowAbsent"] = value; }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsMember)
        {
            Response.Redirect("Dashboard.aspx");
            return;
        }

        if (!int.TryParse(Request.QueryString["id"], out EventId) || (Ev = EventAttendance.GetEvent(EventId, CurrentCompanyId)) == null)
        {
            Response.Redirect("Events.aspx");
            return;
        }

        if (!IsPostBack)
        {
            litTitle.Text = Server.HtmlEncode(Convert.ToString(Ev["EventTitle"]));
            litMeta.Text = Convert.ToDateTime(Ev["EventDate"]).ToString("dd MMM yyyy") +
                           " &middot; " + Server.HtmlEncode(Convert.ToString(Ev["EventType"])) +
                           (string.IsNullOrWhiteSpace(Convert.ToString(Ev["Venue"])) ? "" : " &middot; " + Server.HtmlEncode(Convert.ToString(Ev["Venue"])));
        }

        bool closed = Convert.ToBoolean(Ev["IsClosed"]);
        pnlClosed.Visible = closed;
        txtScan.Enabled = !closed;
        btnScan.Enabled = !closed;

        if (!IsPostBack)
            Bind();
    }

    private void Bind()
    {
        DataTable present = EventAttendance.PresentList(EventId, CurrentCompanyId);
        DataTable absent = EventAttendance.AbsentList(EventId, CurrentCompanyId);

        if (present == null || absent == null)
        {
            toastrError("Unable to load attendance. Has SQL/event_attendance.sql been run? " + EventAttendance.LastError);
            return;
        }

        litPresent.Text = present.Rows.Count.ToString();
        litAbsent.Text = absent.Rows.Count.ToString();
        litTotal.Text = EventAttendance.EligibleCount(CurrentCompanyId).ToString();

        gvPresent.DataSource = present;
        gvPresent.DataBind();
        gvAbsent.DataSource = absent;
        gvAbsent.DataBind();

        gvPresent.Visible = !ShowAbsent;
        gvAbsent.Visible = ShowAbsent;
        btnShowPresent.CssClass = "btn btn-sm " + (ShowAbsent ? "btn-outline-success" : "btn-success");
        btnShowAbsent.CssClass = "btn btn-sm " + (ShowAbsent ? "btn-danger" : "btn-outline-danger");
    }

    // ---------------- marking ----------------

    protected void btnScan_Click(object sender, EventArgs e)
    {
        string input = txtScan.Text.Trim();
        txtScan.Text = "";
        rptMatches.DataSource = null;
        rptMatches.DataBind();

        if (input.Length == 0)
        {
            Bind();
            Focus();
            return;
        }

        // The member QR is a login url holding the CNIC; anything else was typed or came from a plain reader
        string method = input.IndexOf("cnic=", StringComparison.OrdinalIgnoreCase) >= 0 ? "QR" : "Manual";

        DataTable found = EventAttendance.FindMembers(input, CurrentCompanyId);

        if (found == null || found.Rows.Count == 0)
        {
            Message("err", "No member found for \"" + Server.HtmlEncode(input.Length > 60 ? input.Substring(0, 60) : input) + "\".");
        }
        else if (found.Rows.Count == 1)
        {
            MarkOne(found.Rows[0], method);
        }
        else
        {
            Message("warn", found.Rows.Count + " members match. Pick the right one.");
            rptMatches.DataSource = found;
            rptMatches.DataBind();
        }

        Bind();
        Focus();
    }

    protected void rptMatches_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        int id;

        if (e.CommandName == "mark" && int.TryParse(Convert.ToString(e.CommandArgument), out id))
        {
            MarkId(id, "Manual");
        }

        rptMatches.DataSource = null;
        rptMatches.DataBind();
        Bind();
        Focus();
    }

    protected void gv_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        int id;

        if (!int.TryParse(Convert.ToString(e.CommandArgument), out id))
            return;

        if (e.CommandName == "mark")
            MarkId(id, "Manual");
        else if (e.CommandName == "unmark")
            EventAttendance.Unmark(EventId, CurrentCompanyId, id);

        Bind();
    }

    private void MarkOne(DataRow member, string method)
    {
        int id = Convert.ToInt32(member["MemberId"]);
        string who = Server.HtmlEncode(Convert.ToString(member["MemberName"])) + " (" + Server.HtmlEncode(Convert.ToString(member["MemberShipNo"])) + ")";

        switch (EventAttendance.Mark(EventId, CurrentCompanyId, id, method, CurrentUserId))
        {
            case EventAttendance.Marked:
                Message("ok", who + " &mdash; marked present.");
                break;
            case EventAttendance.AlreadyPresent:
                Message("warn", who + " &mdash; already marked present.");
                break;
            default:
                Message("err", "Could not mark " + who + ". The event may be closed.");
                break;
        }
    }

    private void MarkId(int memberId, string method)
    {
        DataRow member = EventAttendance.GetMember(memberId, CurrentCompanyId);

        if (member != null)
            MarkOne(member, method);
        else
            Message("err", "Member not found.");
    }
    // ---------------- lists ----------------

    protected void btnShowPresent_Click(object sender, EventArgs e)
    {
        ShowAbsent = false;
        Bind();
    }

    protected void btnShowAbsent_Click(object sender, EventArgs e)
    {
        ShowAbsent = true;
        Bind();
    }

    protected void btnExport_Click(object sender, EventArgs e)
    {
        string title = Convert.ToString(Ev["EventTitle"]);
        DataTable list;
        string kind;

        if (ShowAbsent)
        {
            kind = "Absent";
            list = EventAttendance.ToExportTable(EventAttendance.AbsentList(EventId, CurrentCompanyId),
                new[] { "MemberShipNo", "MemberName", "MemberFatherName", "CNICNo", "CellNo" },
                new[] { "Membership No", "Name", "Father", "CNIC", "Cell" });
        }
        else
        {
            kind = "Present";
            list = EventAttendance.ToExportTable(EventAttendance.PresentList(EventId, CurrentCompanyId),
                new[] { "MemberShipNo", "MemberName", "MemberFatherName", "CNICNo", "MarkedOn", "Method" },
                new[] { "Membership No", "Name", "Father", "CNIC", "Marked on", "How" });
        }

        var titles = new System.Collections.Generic.List<string>
        {
            "Kathiawar Sunni Vohra Jamat",
            title + " - " + Convert.ToDateTime(Ev["EventDate"]).ToString("dd-MMM-yyyy"),
            kind + " list: " + list.Rows.Count + " members"
        };

        string safe = System.Text.RegularExpressions.Regex.Replace(title, @"[^A-Za-z0-9]+", "-").Trim('-');

        clsExcelExport.StreamDataTable(Context, list, "Event-" + (safe.Length == 0 ? EventId.ToString() : safe) + "-" + kind.ToLower(),
                                       titles, null, true);
    }
    // ---------------- helpers ----------------

    private void Message(string css, string html)
    {
        litMsg.Text = "<div class=\"at-msg " + css + "\">" + html + "</div>";
    }

    // keep the cursor in the scan box for the next card
    private new void Focus()
    {
        if (txtScan.Enabled)
            ScriptManager.RegisterStartupScript(up, GetType(), "focusScan",
                "var t=document.getElementById('" + txtScan.ClientID + "');if(t){t.focus();}", true);
    }

    private void toastrError(string message)
    {
        ScriptManager.RegisterStartupScript(this, GetType(), "te_" + Guid.NewGuid(),
            "toastr.error('" + HttpUtility.JavaScriptStringEncode(message) + "');", true);
    }
}
