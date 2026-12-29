using System;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;

// Election Voting: the counter page of the election day (the staff member sits with the voter).
//   1 find the member by membership no or CNIC   2 his card (vote status, dues)   3 paper ballot (manual) or computerized ballot
//   4 the ballot: tap candidates, "Cast vote"    5 the Vote Casting ID and the next voter
// Page -> clsElectionVoting -> sp_Election_VoterLookup / sp_Election_Ballot / sp_Election_CastBallot (SQL/election_voting.sql).
// The rules (one vote per member and election year, seats per position, valid candidates ...) are checked again in the procedure.
// Staff only: a member login is sent back to the dashboard.
public partial class Admin_ElectionVoting : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private bool IsMember => !string.IsNullOrEmpty(Session["MemberId"]?.ToString()) && Session["MemberId"].ToString() != "0";

    private DataTable _ballot;

    // the voter and the election year chosen on this page (kept in the view state, the procedure checks them again)
    private string VoterId { get { return ViewState["VoterId"] as string ?? ""; } set { ViewState["VoterId"] = value; } }
    private string VoterName { get { return ViewState["VoterName"] as string ?? ""; } set { ViewState["VoterName"] = value; } }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsMember)
        {
            Response.Redirect("Dashboard.aspx");
            return;
        }

        btnManual.Attributes["data-uid"] = btnManual.UniqueID;
        btnCast.Attributes["data-uid"] = btnCast.UniqueID;

        // the browser must not keep a ballot: "Back" after a vote may not show it again
        Response.Cache.SetCacheability(HttpCacheability.NoCache);
        Response.Cache.SetNoStore();

        if (IsPostBack)
            return;

        // the open election years (Active = 0 is "active" in this table); the newest first
        var ds = new DataSet();
        var obj = new clsElection { CompanyID = CurrentCompanyId, Active = "0" };

        ddlElectionYear.Items.Clear();

        if (obj.LoadElectionYearActive(ref ds) && ds.Tables.Count > 0)
        {
            ds.Tables[0].DefaultView.Sort = "ElectionYearID DESC";

            foreach (DataRowView r in ds.Tables[0].DefaultView)
                ddlElectionYear.Items.Add(new ListItem(Convert.ToString(r["ElectionYear"]), Convert.ToString(r["ElectionYearID"])));
        }

        if (ddlElectionYear.Items.Count == 0)
        {
            Message("warning", "No election year is open. Open one in Election Year (Active) first.");
            btnFind.Enabled = false;
        }
    }

    // ------------------------------------------------------------ 1 find the voter

    protected void btnFind_Click(object sender, EventArgs e)
    {
        litMsg.Text = "";
        pnlPick.Visible = pnlVoter.Visible = pnlBallot.Visible = pnlDone.Visible = false;

        if (ddlElectionYear.SelectedValue == "")
        {
            Message("warning", "Select the election year.");
            return;
        }

        if (txtMembershipNo.Text.Trim().Length == 0 && txtCnic.Text.Trim().Length == 0)
        {
            Message("warning", "Enter the membership no or the CNIC no.");
            return;
        }

        var obj = new clsElectionVoting
        {
            CompanyId = CurrentCompanyId,
            ElectionYearId = ddlElectionYear.SelectedValue,
            MemberShipNo = txtMembershipNo.Text.Trim(),
            CnicNo = txtCnic.Text.Trim()
        };
        var ds = new DataSet();

        if (!obj.LookupVoter(ref ds) || ds.Tables.Count == 0)
        {
            Message("danger", string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to look up the member." : obj.ErrMessage);
            return;
        }

        DataTable dt = ds.Tables[0];

        if (dt.Rows.Count == 0)
        {
            Message("warning", "No member found with this membership no / CNIC.");
            return;
        }

        if (dt.Rows.Count > 1)
        {
            rptPick.DataSource = dt;
            rptPick.DataBind();
            pnlPick.Visible = true;
            return;
        }

        ShowVoter(dt.Rows[0]);
    }

    protected void rptPick_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        if (e.CommandName != "pick")
            return;

        var obj = new clsElectionVoting
        {
            CompanyId = CurrentCompanyId,
            ElectionYearId = ddlElectionYear.SelectedValue,
            MemberShipNo = txtMembershipNo.Text.Trim(),
            CnicNo = txtCnic.Text.Trim()
        };
        var ds = new DataSet();

        if (!obj.LookupVoter(ref ds) || ds.Tables.Count == 0)
            return;

        foreach (DataRow r in ds.Tables[0].Rows)
            if (Convert.ToString(r["memberId"]) == Convert.ToString(e.CommandArgument))
            {
                pnlPick.Visible = false;
                ShowVoter(r);
                return;
            }
    }

    // ------------------------------------------------------------ 2 the voter's card

    private void ShowVoter(DataRow r)
    {
        VoterId = Convert.ToString(r["memberId"]);
        VoterName = (Convert.ToString(r["MemberTitle"]) + " " + Convert.ToString(r["MemberName"])).Trim();
        ViewState["VoterShipNo"] = Convert.ToString(r["MemberShipNo"]);

        string pic = PicUrl(r["PicPath"]);
        imgVoter.Src = pic;
        imgVoter.Attributes["data-fallback"] = ResolveUrl("~/Images/avatar.jpg");

        litVoterName.Text = HttpUtility.HtmlEncode(VoterName);
        litVoterLine.Text = HttpUtility.HtmlEncode("Membership No " + r["MemberShipNo"] + "   |   Father: " + r["MemberFatherName"] + "   |   Family: " + r["Family"] +
                                                   "   |   CNIC: " + r["CNICNo"]);

        bool active = Convert.ToInt32(r["IsActive"]) == 1;
        bool canVote = Convert.ToInt32(r["CanVote"]) == 1;     // active, and Member type (DOJ / Overseas only when Election Voter Setup allows it for the year)
        bool voted = r["VotesCasterListID"] != DBNull.Value && Convert.ToString(r["VotesCasterListID"]).Length > 0;
        decimal dues = r["Dues"] == DBNull.Value ? 0 : Convert.ToDecimal(r["Dues"]);

        var b = new System.Text.StringBuilder();
        b.Append("<span class=\"ev-badge ev-info\">" + HttpUtility.HtmlEncode(Convert.ToString(r["MemberType"])) + "</span>");
        b.Append(active ? "<span class=\"ev-badge ev-ok\">Active member</span>" : "<span class=\"ev-badge ev-bad\">Not an active member</span>");
        // the monthly fee balance is shown for information (a positive amount = fee not paid); it does not stop the vote
        b.Append(dues > 0 ? "<span class=\"ev-badge ev-bad\">Fee dues Rs. " + dues.ToString("N0") + "</span>" : "<span class=\"ev-badge ev-ok\">No fee dues</span>");

        if (voted)
        {
            string when = r["VotedAt"] == DBNull.Value ? "" : "  " + Convert.ToDateTime(r["VotedAt"]).ToString("dd-MMM-yyyy HH:mm");
            b.Append("<span class=\"ev-badge ev-bad\">ALREADY VOTED - " + HttpUtility.HtmlEncode(Convert.ToString(r["CastingMethod"])) + ", ID " + r["VotesCasterListID"] + when + "</span>");
        }

        litVoterBadges.Text = b.ToString();

        btnManual.Visible = btnComputerized.Visible = canVote && !voted;
        pnlVoter.Visible = true;

        if (!active)
            Message("warning", "Only an active member can vote.");
        else if (!canVote)
            Message("warning", "A " + Convert.ToString(r["MemberType"]) + " member cannot vote in this election year. It can be allowed in Election Voter Setup.");
        else if (voted)
            Message("danger", "This member has already voted in this election year. A second vote is not allowed.");
    }

    // ------------------------------------------------------------ 3 paper ballot / computerized ballot

    // true when the chosen member has voted meanwhile (or the page is an old one): only the card with "already voted" stays
    private bool AlreadyVoted()
    {
        var obj = new clsElectionVoting
        {
            CompanyId = CurrentCompanyId,
            ElectionYearId = ddlElectionYear.SelectedValue,
            MemberShipNo = ViewState["VoterShipNo"] as string ?? "",
            CnicNo = ""
        };
        var ds = new DataSet();

        if (VoterId.Length == 0 || !obj.LookupVoter(ref ds) || ds.Tables.Count == 0)
            return false;

        foreach (DataRow r in ds.Tables[0].Rows)
            if (Convert.ToString(r["memberId"]) == VoterId && Convert.ToString(r["VotesCasterListID"]).Length > 0)
            {
                litMsg.Text = "";
                pnlBallot.Visible = false;
                ShowVoter(r);
                return true;
            }

        return false;
    }

    protected void btnManual_Click(object sender, EventArgs e)
    {
        if (!AlreadyVoted())
            Save("0", null);
    }

    protected void btnComputerized_Click(object sender, EventArgs e)
    {
        litMsg.Text = "";

        if (VoterId.Length == 0)
        {
            Message("warning", "Find the voter first.");
            return;
        }

        if (AlreadyVoted() || !BindBallot())
            return;

        btnManual.Visible = btnComputerized.Visible = false;
        pnlBallot.Visible = true;
    }

    private bool BindBallot()
    {
        var obj = new clsElectionVoting { CompanyId = CurrentCompanyId, ElectionYearId = ddlElectionYear.SelectedValue };
        var ds = new DataSet();

        if (!obj.LoadBallot(ref ds) || ds.Tables.Count == 0)
        {
            Message("danger", string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to load the ballot." : obj.ErrMessage);
            return false;
        }

        _ballot = ds.Tables[0];

        if (_ballot.Rows.Count == 0)
        {
            Message("info", "No position of this election year needs voting (all are unopposed or have no candidate). Use the paper ballot button to record the member only.");
            return false;
        }

        // one block per position (in the order of the positions)
        DataTable positions = _ballot.DefaultView.ToTable(true, "ElectionPositionID", "PositionName", "Sits", "OrderID");
        positions.DefaultView.Sort = "OrderID ASC, PositionName ASC";

        rptPositions.DataSource = positions.DefaultView;
        rptPositions.DataBind();
        return true;
    }

    protected void rptPositions_ItemDataBound(object sender, RepeaterItemEventArgs e)
    {
        if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem)
            return;

        var pos = (DataRowView)e.Item.DataItem;
        var rpt = (Repeater)e.Item.FindControl("rptCandidates");

        var view = new DataView(_ballot) { RowFilter = "ElectionPositionID = " + Convert.ToInt32(pos["ElectionPositionID"]), Sort = "MemberName ASC" };
        rpt.DataSource = view;
        rpt.DataBind();
    }

    // ------------------------------------------------------------ 4 cast the vote

    protected void btnCast_Click(object sender, EventArgs e)
    {
        string[] chosen = Request.Form.GetValues("cand") ?? new string[0];

        if (AlreadyVoted())
            return;

        if (!Save("1", chosen.Distinct().ToList()))
        {
            // refused (too many in a position ...): show the ballot again with the ticks kept
            BindBallot();
            pnlBallot.Visible = true;
            btnManual.Visible = btnComputerized.Visible = false;
        }
    }

    // saves through the procedure; true = saved and the "done" panel is shown
    private bool Save(string method, System.Collections.Generic.IList<string> candidates)
    {
        litMsg.Text = "";

        if (VoterId.Length == 0 || ddlElectionYear.SelectedValue == "")
        {
            Message("warning", "Find the voter first.");
            return false;
        }

        var obj = new clsElectionVoting
        {
            CompanyId = CurrentCompanyId,
            ElectionYearId = ddlElectionYear.SelectedValue,
            VoterMemberId = VoterId,
            CastingMethod = method
        };

        if (!obj.CastBallot(candidates))
        {
            Message("danger", obj.ErrMessage);
            return false;
        }

        pnlFind.Visible = pnlPick.Visible = pnlVoter.Visible = pnlBallot.Visible = false;
        litDoneName.Text = HttpUtility.HtmlEncode(VoterName);
        litDoneId.Text = HttpUtility.HtmlEncode(obj.VotesCasterListId);
        litDoneMethod.Text = method == "1"
            ? "<span class=\"ev-badge ev-ok\">Computerized ballot</span>"
            : "<span class=\"ev-badge ev-info\">Paper ballot (manual) - the paper is counted by hand</span>";
        pnlDone.Visible = true;
        return true;
    }

    protected void btnReset_Click(object sender, EventArgs e)
    {
        Response.Redirect("ElectionVoting.aspx?y=" + HttpUtility.UrlEncode(ddlElectionYear.SelectedValue));
    }

    // ------------------------------------------------------------ helpers

    protected string PicUrl(object picPath)
    {
        string p = modGeneral.ResolveAdminPicPath(Convert.ToString(picPath));
        return ResolveUrl(string.IsNullOrEmpty(p) ? "~/Images/avatar.jpg" : p);
    }

    // a candidate ticked before a refused save stays ticked
    protected string Checked(object contributorId)
    {
        string[] chosen = Request.Form.GetValues("cand");
        return chosen != null && chosen.Contains(Convert.ToString(contributorId)) ? "checked=\"checked\"" : "";
    }

    private void Message(string kind, string text)
    {
        litMsg.Text = "<div class=\"alert alert-" + kind + " py-2\">" + HttpUtility.HtmlEncode(text) + "</div>";
    }
}
