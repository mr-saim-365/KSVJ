using System;
using System.Data;
using System.Web;
using System.Web.UI.WebControls;

// Setup -> Working Fiscal Year: the year this login works in (reports, ledgers, opening balances).
// Default at login = the fiscal year marked Active; here the user may switch to another year for the rest of the login.
// Staff only: a member login is sent back to the dashboard.
public partial class Admin_WorkingFiscalYear : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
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

        FiscalYearSession.EnsureSet(Session);
        FillYears();
        ShowCurrent();
    }

    private void FillYears()
    {
        DataTable dt = FiscalYearSession.List(CurrentCompanyId);

        ddlFiscalYear.Items.Clear();

        if (dt == null)
            return;

        foreach (DataRow r in dt.Rows)
        {
            bool active = Convert.ToString(r["Active"]).Equals("True", StringComparison.OrdinalIgnoreCase);

            ddlFiscalYear.Items.Add(new ListItem(
                Convert.ToString(r["YearName"]) + (active ? "  - Active year" : ""),
                Convert.ToString(r["FiscalYearId"])));
        }

        string current = Convert.ToString(Session["ActiveFYID"]);

        if (ddlFiscalYear.Items.FindByValue(current) != null)
            ddlFiscalYear.SelectedValue = current;
    }

    private void ShowCurrent()
    {
        string name = Convert.ToString(Session["FYName"]);

        litCurrent.Text = HttpUtility.HtmlEncode(string.IsNullOrEmpty(name) ? "(no fiscal year found)" : name);

        string from = Convert.ToString(Session["FYDateFrom"]);
        string to = Convert.ToString(Session["FYDateTo"]);
        DateTime f, t;

        string period = DateTime.TryParse(from, out f) && DateTime.TryParse(to, out t)
            ? f.ToString("dd-MMM-yyyy") + " to " + t.ToString("dd-MMM-yyyy") : "";

        bool isActive = Convert.ToString(Session["FYActive"]) == "True";

        litCurrentNote.Text = HttpUtility.HtmlEncode(period + (period.Length > 0 ? "   |   " : "") +
            (isActive ? "this is the active fiscal year" : "not the active fiscal year (chosen by you for this login)"));
    }

    protected void btnUse_Click(object sender, EventArgs e)
    {
        if (!FiscalYearSession.Apply(Session, CurrentCompanyId, ddlFiscalYear.SelectedValue))
        {
            Message("danger", "The fiscal years could not be loaded.");
            return;
        }

        FillYears();
        ShowCurrent();
        Message("success", "Now working in " + Convert.ToString(Session["FYName"]) + ".");
    }

    protected void btnActive_Click(object sender, EventArgs e)
    {
        if (!FiscalYearSession.Apply(Session, CurrentCompanyId))
        {
            Message("danger", "The fiscal years could not be loaded.");
            return;
        }

        FillYears();
        ShowCurrent();
        Message("success", "Back on the active fiscal year: " + Convert.ToString(Session["FYName"]) + ".");
    }

    private void Message(string kind, string text)
    {
        litMsg.Text = "<div class=\"alert alert-" + kind + " py-2 mt-3 mb-0\">" + HttpUtility.HtmlEncode(text) + "</div>";
    }
}
