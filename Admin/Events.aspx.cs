using System;
using System.Data;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

// Events list: add an event, open its attendance, close / reopen, remove.
// Staff only (a member login is sent back to the dashboard).
public partial class Admin_Events : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string CurrentUserId => Session["UserId"]?.ToString();
    private bool IsMember => !string.IsNullOrEmpty(Session["MemberId"]?.ToString()) && Session["MemberId"].ToString() != "0";

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsMember)
        {
            Response.Redirect("Dashboard.aspx");
            return;
        }

        if (IsPostBack)
            return;

        txtDate.Text = DateTime.Today.ToString("yyyy-MM-dd");
        LoadEvents();
    }

    private void LoadEvents()
    {
        DataTable dt = EventAttendance.ListEvents(CurrentCompanyId);

        if (dt == null)
        {
            toastrError("Unable to load events. Has SQL/event_attendance.sql been run? " + EventAttendance.LastError);
            dt = new DataTable();
        }

        rptEvents.DataSource = dt;
        rptEvents.DataBind();
        pnlNone.Visible = dt.Rows.Count == 0;
    }

    protected void btnAdd_Click(object sender, EventArgs e)
    {
        string title = txtTitle.Text.Trim();
        DateTime date;

        if (title.Length == 0)
        {
            toastrError("Please enter the event title.");
            return;
        }

        if (!DateTime.TryParse(txtDate.Text, out date))
        {
            toastrError("Please pick the event date.");
            return;
        }

        if (!EventAttendance.AddEvent(CurrentCompanyId, title, ddlType.SelectedValue, date, txtVenue.Text, "", CurrentUserId))
        {
            toastrError("Unable to add the event. " + EventAttendance.LastError);
            return;
        }

        txtTitle.Text = "";
        txtVenue.Text = "";
        LoadEvents();
        toastrSuccess("Event added.");
    }

    protected void rptEvents_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        string[] parts = Convert.ToString(e.CommandArgument).Split('|');
        int id;

        if (!int.TryParse(parts[0], out id))
            return;

        if (e.CommandName == "toggle")
        {
            bool wasClosed = parts.Length > 1 && parts[1].Equals("True", StringComparison.OrdinalIgnoreCase);
            EventAttendance.SetClosed(id, CurrentCompanyId, !wasClosed);
        }
        else if (e.CommandName == "remove")
        {
            EventAttendance.DeleteEvent(id, CurrentCompanyId);
        }

        LoadEvents();
    }

    private void toastrError(string message)
    {
        ScriptManager.RegisterStartupScript(this, GetType(), "te_" + Guid.NewGuid(),
            "toastr.error('" + HttpUtility.JavaScriptStringEncode(message) + "');", true);
    }

    private void toastrSuccess(string message)
    {
        ScriptManager.RegisterStartupScript(this, GetType(), "ts_" + Guid.NewGuid(),
            "toastr.success('" + HttpUtility.JavaScriptStringEncode(message) + "');", true);
    }
}
