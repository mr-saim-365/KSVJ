using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;

// Election Result: turnout, the votes of every candidate (ranked inside the position) and the list of voters of one election year;
// print and Excel (Result + Voters sheets). Paper (manual) ballots are counted by hand and typed in here; Declare Result marks the winners.
// Page -> clsElectionVoting -> sp_Election_Result (SQL/election_voting.sql). Staff only.
public partial class Admin_ElectionResult : System.Web.UI.Page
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

        // every election year, the newest first (an open year is preselected)
        var ds = new DataSet();
        var obj = new clsElection { CompanyID = CurrentCompanyId };

        ddlElectionYear.Items.Clear();

        if (obj.SearchElectionYear(ref ds) && ds.Tables.Count > 0)
        {
            ds.Tables[0].DefaultView.Sort = "ElectionYearID DESC";

            foreach (DataRowView r in ds.Tables[0].DefaultView)
            {
                bool open = Convert.ToString(r["Active"]) == "False" || Convert.ToString(r["Active"]) == "0";
                ddlElectionYear.Items.Add(new ListItem(Convert.ToString(r["ElectionYear"]) + (open ? "  (open)" : ""), Convert.ToString(r["ElectionYearID"])));
            }
        }

        if (ddlElectionYear.Items.Count == 0)
        {
            Message("warning", "No election year exists.");
            return;
        }

        string y = (Request.QueryString["y"] ?? "").Trim();

        if (y.Length > 0 && ddlElectionYear.Items.FindByValue(y) != null)
        {
            ddlElectionYear.SelectedValue = y;
            btnShow_Click(btnShow, EventArgs.Empty);      // opened from a link (?y=<election year id>): show it at once
        }
    }

    private DataSet Load()
    {
        if (ddlElectionYear.SelectedValue == "")
        {
            Message("warning", "Select the election year.");
            return null;
        }

        var obj = new clsElectionVoting { CompanyId = CurrentCompanyId, ElectionYearId = ddlElectionYear.SelectedValue };
        var ds = new DataSet();

        if (!obj.LoadResult(ref ds) || ds.Tables.Count < 3)
        {
            Message("danger", string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to load the result." : obj.ErrMessage);
            return null;
        }

        return ds;
    }

    protected void btnShow_Click(object sender, EventArgs e)
    {
        litMsg.Text = "";
        litResult.Text = "";
        pnlEntry.Visible = false;
        ShowResult();
    }

    // the result of the chosen year; for an open year also the paper votes and Declare Result buttons
    private void ShowResult()
    {
        litResult.Text = "";
        btnPrint.Visible = btnPaper.Visible = btnDeclare.Visible = btnClose.Visible = false;

        DataSet ds = Load();

        if (ds == null)
            return;

        litResult.Text = Render(ds);
        btnPrint.Visible = true;

        bool open = ddlElectionYear.SelectedItem.Text.EndsWith("(open)") && ds.Tables[1].Rows.Count > 0;
        btnPaper.Visible = btnDeclare.Visible = open;
        btnClose.Visible = open && ds.Tables[1].AsEnumerable().Any(r => Convert.ToString(r["Elected"]) == "Yes");
        pnlEntry.Visible = pnlEntry.Visible && open;

        if (pnlEntry.Visible)
            BindEntry(ds.Tables[1]);
    }

    private void BindEntry(DataTable candidates)
    {
        var rows = new DataTable();
        foreach (string c in new[] { "Id", "Position", "Candidate" })
            rows.Columns.Add(c);
        rows.Columns.Add("Computer", typeof(int));
        rows.Columns.Add("Paper", typeof(int));
        rows.Columns.Add("Total", typeof(int));
        rows.Columns.Add("OnBallot", typeof(bool));
        rows.Columns.Add("Elected", typeof(bool));

        foreach (DataRow r in candidates.Rows)
        {
            if (Convert.ToString(r["Withdrawn"]) == "Yes")
                continue;

            int total = Convert.ToInt32(r["Votes"]), paper = Convert.ToInt32(r["PaperVotes"]);

            rows.Rows.Add(Convert.ToString(r["ElectionContributorsID"]), Convert.ToString(r["PositionName"]),
                Convert.ToString(r["MemberName"]) + " / " + Convert.ToString(r["MemberFatherName"]), total - paper, paper, total,
                Convert.ToString(r["VotingRequired"]) == "Opposed" && Convert.ToString(r["Unopposed"]) != "Yes",
                Convert.ToString(r["Elected"]) == "Yes");
        }

        rptEntry.DataSource = rows;
        rptEntry.DataBind();
    }

    private clsElectionVoting Voting()
    {
        return new clsElectionVoting { CompanyId = CurrentCompanyId, ElectionYearId = ddlElectionYear.SelectedValue };
    }

    protected void btnPaper_Click(object sender, EventArgs e)
    {
        litMsg.Text = "";
        pnlEntry.Visible = !pnlEntry.Visible;
        ShowResult();
    }

    protected void btnSavePaper_Click(object sender, EventArgs e)
    {
        litMsg.Text = "";
        var changes = new Dictionary<string, int>();

        // check every box before saving any
        foreach (RepeaterItem item in rptEntry.Items)
        {
            var box = (TextBox)item.FindControl("txtPaper");

            if (!box.Visible)
                continue;

            string text = box.Text.Trim();
            int votes = 0;

            if (text.Length > 0 && (!int.TryParse(text, out votes) || votes < 0))
            {
                Message("danger", "Paper votes must be whole numbers. '" + text + "' is not.");
                return;
            }

            if (votes.ToString() != ((HiddenField)item.FindControl("hdnPaper")).Value)
                changes[((HiddenField)item.FindControl("hdnId")).Value] = votes;
        }

        foreach (var change in changes)
        {
            var obj = Voting();

            if (!obj.SavePaperCount(change.Key, change.Value, Session["UserId"]?.ToString()))
            {
                Message("danger", obj.ErrMessage);
                return;
            }
        }

        ShowResult();
        Message("success", changes.Count == 0 ? "Nothing was changed." : "Paper votes saved. Press Declare Result to mark the winners from the new totals.");
    }

    protected void btnDeclare_Click(object sender, EventArgs e)
    {
        litMsg.Text = "";
        var obj = Voting();
        var ds = new DataSet();

        if (!obj.Declare(ref ds))
        {
            Message("danger", obj.ErrMessage);
            return;
        }

        int elected = Convert.ToInt32(ds.Tables[0].Rows[0]["Elected"]);
        int empty = Convert.ToInt32(ds.Tables[0].Rows[0]["EmptySeats"]);

        pnlEntry.Visible = empty > 0;     // the undecided seats are filled by hand there
        ShowResult();
        Message(empty > 0 ? "warning" : "success", elected + " marked Elected." + (empty > 0
            ? " " + empty + " seat(s) are still empty (a tie, no votes or too few candidates): use 'Mark elected' below."
            : ""));
    }

    // the last step: the year becomes Closed, for good
    protected void btnClose_Click(object sender, EventArgs e)
    {
        litMsg.Text = "";
        var obj = Voting();

        if (!obj.CloseYear())
        {
            Message("danger", obj.ErrMessage);
            return;
        }

        ddlElectionYear.SelectedItem.Text = ddlElectionYear.SelectedItem.Text.Replace("(open)", "").Trim();
        pnlEntry.Visible = false;
        ShowResult();
        Message("success", "The election year is closed. The result below is final.");
    }

    // where the year stands: voting, winners declared, closed
    private string Steps(bool declared, bool closed)
    {
        string[] names = { "1. Voting and paper votes", "2. Winners declared", "3. Year closed" };
        bool[] done = { declared || closed, declared, closed };
        var sb = new StringBuilder("<div class=\"er-steps\">");

        for (int i = 0; i < names.Length; i++)
            sb.Append("<span class=\"" + (done[i] ? "done" : "") + "\">" + (done[i] ? "&#10003; " : "") + names[i] + "</span>");

        return sb.Append("</div>").ToString();
    }

    // the elected members of every position, at the top of the result
    private string Winners(DataTable cands, bool closed)
    {
        var sb = new StringBuilder("<div class=\"er-pos\"><div class=\"er-pos-h\"><span><b>Elected members</b></span></div>");
        var won = cands.AsEnumerable().Where(r => Convert.ToString(r["Elected"]) == "Yes").ToList();

        if (won.Count == 0)
            return sb.Append("<div class=\"p-3 text-muted\">" + (closed ? "No winners were recorded for this year." : "Not declared yet.") + "</div></div>").ToString();

        sb.Append("<div class=\"er-win\">");

        foreach (DataRow r in won)
        {
            string pic = modGeneral.ResolveAdminPicPath(Convert.ToString(r["PicPath"]));
            string avatar = ResolveUrl("~/Images/avatar.jpg");

            sb.Append("<div class=\"w\"><img src=\"" + H(string.IsNullOrEmpty(pic) ? avatar : ResolveUrl(pic)) + "\" onerror=\"this.onerror=null;this.src='" + avatar + "';\" alt=\"\" />" +
                      "<div><div class=\"p\">" + H(Convert.ToString(r["PositionName"])) + "</div><div class=\"n\">" + H(Convert.ToString(r["MemberName"])) + "</div>" +
                      "<div class=\"s\">" + H(Convert.ToString(r["MemberFatherName"])) + " &middot; " + H(Convert.ToString(r["MemberShipNo"])) + "</div></div></div>");
        }

        return sb.Append("</div></div>").ToString();
    }

    protected void rptEntry_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        litMsg.Text = "";
        var obj = Voting();

        if (!obj.SetElected(Convert.ToString(e.CommandArgument), e.CommandName == "Elect"))
            Message("danger", obj.ErrMessage);

        ShowResult();
    }

    private string Render(DataSet ds)
    {
        string year = ddlElectionYear.SelectedItem.Text.Replace("(open)", "").Trim();
        DataRow t = ds.Tables[0].Rows[0];
        int voters = Convert.ToInt32(t["Voters"] == DBNull.Value ? 0 : t["Voters"]);
        int comp = Convert.ToInt32(t["Computerized"] == DBNull.Value ? 0 : t["Computerized"]);
        int manual = Convert.ToInt32(t["Manual"] == DBNull.Value ? 0 : t["Manual"]);
        int members = Convert.ToInt32(t["ActiveMembers"] == DBNull.Value ? 0 : t["ActiveMembers"]);

        var sb = new StringBuilder();
        sb.Append("<h5 class=\"mb-1\">Election Result " + H(year) + "</h5>");
        sb.Append("<div class=\"text-muted mb-2\" style=\"font-size:12px;\">Kathiawar Sunni Vohra Jamat &nbsp;|&nbsp; printed " + DateTime.Now.ToString("dd-MMM-yyyy HH:mm") +
                  " &nbsp;|&nbsp; votes = computerized ballots + hand-counted paper votes</div>");

        bool closed = !ddlElectionYear.SelectedItem.Text.EndsWith("(open)");
        bool declared = ds.Tables[1].AsEnumerable().Any(r => Convert.ToString(r["Elected"]) == "Yes");
        sb.Append(Steps(declared, closed));

        sb.Append("<div class=\"er-kpis\">");
        sb.Append(Kpi("Voters", voters.ToString("N0"), "members who voted"));
        sb.Append(Kpi("Computerized", comp.ToString("N0"), "ballots on this system"));
        sb.Append(Kpi("Paper (manual)", manual.ToString("N0"), "counted by hand"));
        sb.Append(Kpi("Turnout", members > 0 ? (voters * 100.0 / members).ToString("0.0") + " %" : "-", "of " + members.ToString("N0") + " active Members"));
        sb.Append("</div>");

        // the candidates of every position
        DataTable cands = ds.Tables[1];

        if (cands.Rows.Count == 0)
            sb.Append("<div class=\"alert alert-info py-2\">This election year has no candidates.</div>");

        else
            sb.Append(Winners(cands, closed));

        foreach (var g in cands.AsEnumerable().GroupBy(r => Convert.ToInt32(r["ElectionPositionID"])))
        {
            DataRow first = g.First();
            int sits = Convert.ToInt32(first["Sits"]);
            bool opposed = Convert.ToString(first["VotingRequired"]) == "Opposed";
            int max = g.Max(r => Convert.ToInt32(r["Votes"]));

            sb.Append("<div class=\"er-pos\"><div class=\"er-pos-h\"><span><b>" + H(Convert.ToString(first["PositionName"])) + "</b></span><span>" +
                      sits + " seat(s) &nbsp;-&nbsp; " + (opposed ? "contested (voting)" : "unopposed") + "</span></div>");
            sb.Append("<table class=\"er-table\"><thead><tr><th style=\"width:50px;\">Rank</th><th style=\"width:120px;\">Membership No</th><th>Candidate</th><th>Family</th>" +
                      "<th style=\"width:30%;\">Votes</th><th style=\"width:150px;\">Status</th></tr></thead><tbody>");

            int rank = 0;

            foreach (DataRow r in g)
            {
                bool withdrawn = Convert.ToString(r["Withdrawn"]) == "Yes";

                if (!withdrawn)
                    rank++;

                int votes = Convert.ToInt32(r["Votes"]);
                bool leading = opposed && !withdrawn && rank <= sits && votes > 0;
                string css = withdrawn ? "out" : leading ? "lead" : "";

                var status = new StringBuilder();
                if (withdrawn) status.Append("<span class=\"er-badge r\">Withdrawn</span> ");
                if (!opposed || Convert.ToString(r["Unopposed"]) == "Yes") status.Append("<span class=\"er-badge\">Unopposed</span> ");
                if (leading) status.Append("<span class=\"er-badge g\">Leading</span> ");
                if (Convert.ToString(r["Elected"]) == "Yes") status.Append("<span class=\"er-badge g\">Elected</span>");

                sb.Append("<tr class=\"" + css + "\"><td>" + (withdrawn ? "-" : rank.ToString()) + "</td><td>" + H(Convert.ToString(r["MemberShipNo"])) + "</td><td><b>" +
                          H(Convert.ToString(r["MemberName"])) + "</b> <span class=\"text-muted\">/ " + H(Convert.ToString(r["MemberFatherName"])) + "</span></td><td>" +
                          H(Convert.ToString(r["Family"])) + "</td><td>");

                if (opposed)
                {
                    int pct = max > 0 ? (int)Math.Round(votes * 100.0 / max) : 0;
                    sb.Append("<div class=\"d-flex align-items-center gap-2\"><div style=\"flex:1;\"><div class=\"er-bar\" style=\"width:" + pct + "%;\"></div></div><b class=\"er-n\">" + votes.ToString("N0") + "</b></div>");
                }
                else
                    sb.Append("<span class=\"text-muted\">no voting</span>");

                sb.Append("</td><td>" + status + "</td></tr>");
            }

            sb.Append("</tbody></table></div>");
        }

        // who voted
        DataTable v = ds.Tables[2];
        sb.Append("<details class=\"mt-3\"" + (v.Rows.Count <= 60 ? " open" : "") + "><summary class=\"fw-bold\">Voters (" + v.Rows.Count.ToString("N0") + ") - who voted, not for whom</summary>");
        sb.Append("<table class=\"er-table mt-2\"><thead><tr><th>ID</th><th>Membership No</th><th>Member</th><th>Family</th><th>Method</th><th>Time</th></tr></thead><tbody>");

        foreach (DataRow r in v.Rows)
            sb.Append("<tr><td>" + r["VotesCasterListID"] + "</td><td>" + H(Convert.ToString(r["MemberShipNo"])) + "</td><td>" + H(Convert.ToString(r["MemberName"])) +
                      " <span class=\"text-muted\">/ " + H(Convert.ToString(r["MemberFatherName"])) + "</span></td><td>" + H(Convert.ToString(r["Family"])) + "</td><td>" +
                      H(Convert.ToString(r["Method"])) + "</td><td>" + (r["VotedAt"] == DBNull.Value ? "" : Convert.ToDateTime(r["VotedAt"]).ToString("dd-MMM-yyyy HH:mm")) + "</td></tr>");

        sb.Append("</tbody></table></details>");

        if (declared)
            sb.Append("<div class=\"er-sign\"><span>Election Officer</span><span>President</span><span>General Secretary</span></div>");

        return sb.ToString();
    }

    protected void btnExcel_Click(object sender, EventArgs e)
    {
        DataSet ds = Load();

        if (ds == null)
            return;

        // sheet 1: the candidates with their votes; sheet 2: the voters
        var result = new DataTable();
        foreach (string c in new[] { "Position", "Seats", "Voting", "Rank", "Membership No", "Candidate", "Father Name", "Family", "Votes", "Unopposed", "Withdrawn", "Elected" })
            result.Columns.Add(c);

        foreach (var g in ds.Tables[1].AsEnumerable().GroupBy(r => Convert.ToInt32(r["ElectionPositionID"])))
        {
            int rank = 0;

            foreach (DataRow r in g)
            {
                bool withdrawn = Convert.ToString(r["Withdrawn"]) == "Yes";

                if (!withdrawn)
                    rank++;

                result.Rows.Add(r["PositionName"], r["Sits"], r["VotingRequired"], withdrawn ? "" : rank.ToString(), r["MemberShipNo"], r["MemberName"], r["MemberFatherName"],
                                r["Family"], r["Votes"], r["Unopposed"], r["Withdrawn"], r["Elected"]);
            }
        }

        var voters = new DataTable();
        foreach (string c in new[] { "ID", "Membership No", "Member", "Father Name", "Family", "Method", "Time" })
            voters.Columns.Add(c);

        foreach (DataRow r in ds.Tables[2].Rows)
            voters.Rows.Add(r["VotesCasterListID"], r["MemberShipNo"], r["MemberName"], r["MemberFatherName"], r["Family"], r["Method"],
                            r["VotedAt"] == DBNull.Value ? "" : Convert.ToDateTime(r["VotedAt"]).ToString("dd-MMM-yyyy HH:mm"));

        var sheets = new List<KeyValuePair<string, DataTable>>
        {
            new KeyValuePair<string, DataTable>("Result", result),
            new KeyValuePair<string, DataTable>("Voters", voters)
        };

        string year = System.Text.RegularExpressions.Regex.Replace(ddlElectionYear.SelectedItem.Text.Replace("(open)", ""), "[^0-9A-Za-z-]", "");
        clsExcelExport.StreamWorkbook(Context, sheets, "ElectionResult-" + year + ".xlsx");
    }

    private static string Kpi(string label, string value, string sub)
    {
        return "<div class=\"er-kpi\"><div class=\"l\">" + H(label) + "</div><div class=\"v\">" + H(value) + "</div><div class=\"s\">" + H(sub) + "</div></div>";
    }

    private static string H(string s)
    {
        return HttpUtility.HtmlEncode(s ?? "");
    }

    private void Message(string kind, string text)
    {
        litMsg.Text = "<div class=\"alert alert-" + kind + " py-2\">" + HttpUtility.HtmlEncode(text) + "</div>";
    }
}
