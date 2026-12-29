using System;
using System.Data;
using System.Web;
using System.Web.UI.WebControls;

// Election Voter Setup: who may vote in each election year. A Member may always vote; DOJ and Overseas only when ticked here
// (default: not allowed). Page -> clsElectionVoting -> sp_Election_VoterRule_sel / _upd (SQL/election_voting.sql).
// The Election Voting screen and sp_Election_CastBallot read this rule. Staff only.
public partial class Admin_ElectionVoterSetup : System.Web.UI.Page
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

        if (!IsPostBack)
            BindYears();
    }

    private void BindYears()
    {
        var obj = new clsElectionVoting { CompanyId = CurrentCompanyId };
        var ds = new DataSet();

        if (!obj.LoadVoterRules(ref ds) || ds.Tables.Count == 0)
        {
            Message("danger", string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to load the election years." : obj.ErrMessage);
            return;
        }

        rptYears.DataSource = ds.Tables[0];
        rptYears.DataBind();

        if (ds.Tables[0].Rows.Count == 0)
            Message("info", "No election year exists.");
    }

    protected void rptYears_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        if (e.CommandName != "save")
            return;

        var doj = (CheckBox)e.Item.FindControl("chkDoj");
        var overseas = (CheckBox)e.Item.FindControl("chkOverseas");

        var obj = new clsElectionVoting { CompanyId = CurrentCompanyId, ElectionYearId = Convert.ToString(e.CommandArgument) };

        if (!obj.SaveVoterRule(doj.Checked, overseas.Checked, Session["UserName"]?.ToString() ?? Session["UserId"]?.ToString()))
        {
            Message("danger", obj.ErrMessage);
            return;
        }

        Message("success", "Saved: DOJ " + (doj.Checked ? "may" : "may not") + " vote, Overseas " + (overseas.Checked ? "may" : "may not") + " vote.");
        BindYears();
    }

    private void Message(string kind, string text)
    {
        litMsg.Text = "<div class=\"alert alert-" + kind + " py-2\">" + HttpUtility.HtmlEncode(text) + "</div>";
    }
}
