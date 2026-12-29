using System;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class MemberElectionContributorList : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindElectionYearDropdown();
            SelectActiveElectionYear();
            BindGrid();
        }
    }

    private void BindElectionYearDropdown()
    {
        var electionObj = new clsElection { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (electionObj.LoadElectionYearActive(ref ds) && ds.Tables.Count > 0)
        {
            modGeneral.PopulateComboBox(ds, ddlElectionYearSearch, "ElectionYearID", "ElectionYear", "Select Election Year");
        }
    }

    /// <summary>
    /// Defaults the search filter to the currently active election year (if
    /// one exists), so the page lands on something useful instead of a
    /// blank grid. Handles Active coming back as either a bit-as-bool
    /// ("True"/"False") or plain varchar ("1"/"0").
    /// </summary>
    private void SelectActiveElectionYear()
    {
        var electionObj = new clsElection { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (!electionObj.LoadElectionYearActive(ref ds) || ds.Tables.Count == 0)
            return;

        foreach (DataRow row in ds.Tables[0].Rows)
        {
            if (!row.Table.Columns.Contains("Active")) break;

            string activeRaw = row["Active"]?.ToString();
            bool isActive = activeRaw == "0" || string.Equals(activeRaw, "False", StringComparison.OrdinalIgnoreCase);   // 0 = active

            if (isActive)
            {
                string yearId = row["ElectionYearID"].ToString();
                var item = ddlElectionYearSearch.Items.FindByValue(yearId);
                if (item != null)
                {
                    ddlElectionYearSearch.SelectedValue = yearId;
                    return;
                }
            }
        }
    }

    /// <summary>
    /// FIX: the TableSection assignment previously only ran on the "success"
    /// path, skipped entirely when no year was selected - meaning the header
    /// rendered as a plain row (not inside &lt;thead&gt;) in that case, which
    /// is exactly the structural mismatch that broke DataTables re-init and
    /// froze every button on the page. Now applied unconditionally, in every
    /// path, right after every DataBind() call.
    /// </summary>
    private void BindGrid()
    {
        if (ddlElectionYearSearch.SelectedValue == "0")
        {
            toastrError("Please select an Election Year.");
            gvContributor.DataSource = null;
            gvContributor.DataBind();
            gvContributor.HeaderRow.TableSection = TableRowSection.TableHeader;
            return;
        }

        var electionObj = new clsElection { ElectionYearID = ddlElectionYearSearch.SelectedValue, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (!electionObj.SearchElectionContributors(ref ds))
        {
            toastrError(electionObj.ErrMessage);
            gvContributor.DataSource = null;
            gvContributor.DataBind();
            gvContributor.HeaderRow.TableSection = TableRowSection.TableHeader;
            return;
        }

        LoadCounts();
        gvContributor.DataSource = (ds.Tables.Count > 0) ? ds.Tables[0] : null;
        gvContributor.DataBind();
        if (gvContributor.HeaderRow != null) gvContributor.HeaderRow.TableSection = TableRowSection.TableHeader;

        // one line above the list instead of repeating the year and its status on every row
        lblSummary.Text = "";
        if (ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0)
        {
            DataTable rows = ds.Tables[0];
            int positions = rows.DefaultView.ToTable(true, "PositionName").Rows.Count;
            string status = Convert.ToString(rows.Rows[0]["ElectionStatus"]);
            lblSummary.Text = string.Format("<span class='status-badge {0}'>{1}</span> <span class='ms-2'><b>{2}</b> contributors for <b>{3}</b> positions &middot; <b>{4:N0}</b> voters ({5:N0} computer, {6:N0} paper)</span>",
                status == "Open" ? "status-open" : "status-closed", status, rows.Rows.Count, positions, _voters, _computerVoters, _paperVoters);
        }
    }

    // voters of the year and, per contributor, the seats of the position and the paper part of the votes
    private int _voters, _computerVoters, _paperVoters;
    private readonly System.Collections.Generic.Dictionary<string, DataRow> _counts = new System.Collections.Generic.Dictionary<string, DataRow>();

    private void LoadCounts()
    {
        var obj = new clsElectionVoting { CompanyId = CurrentCompanyId, ElectionYearId = ddlElectionYearSearch.SelectedValue };
        var ds = new DataSet();

        if (!obj.LoadResult(ref ds) || ds.Tables.Count < 2)
        {
            toastrError(obj.ErrMessage);
            return;
        }

        DataRow turnout = ds.Tables[0].Rows[0];
        _voters = Number(turnout["Voters"]);
        _computerVoters = Number(turnout["Computerized"]);
        _paperVoters = Number(turnout["Manual"]);

        foreach (DataRow r in ds.Tables[1].Rows)
            _counts[Convert.ToString(r["ElectionContributorsID"])] = r;
    }

    private static int Number(object value)
    {
        return value == DBNull.Value ? 0 : Convert.ToInt32(value);
    }

    protected void btnSearch_Click(object sender, EventArgs e)
    {
        BindGrid();
    }

    protected void btnAddNew_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/MemberElectionContributorManage.aspx");
    }

    /// <summary>Locks Edit/Delete once the election year is Closed.</summary>
    protected void gvContributor_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;

        e.Row.Attributes["data-position"] = Convert.ToString(DataBinder.Eval(e.Row.DataItem, "PositionName"));

        DataRow count;
        if (_counts.TryGetValue(Convert.ToString(DataBinder.Eval(e.Row.DataItem, "ElectionContributorsID")), out count))
        {
            int total = Number(count["Votes"]), paper = Number(count["PaperVotes"]);
            ((Literal)e.Row.FindControl("litComputer")).Text = (total - paper).ToString("N0");
            ((Literal)e.Row.FindControl("litPaper")).Text = paper.ToString("N0");
            ((Literal)e.Row.FindControl("litTotal")).Text = total.ToString("N0");
            ((Literal)e.Row.FindControl("litPercent")).Text = _voters > 0 ? (total * 100.0 / _voters).ToString("0.0") + " %" : "-";
            e.Row.Attributes["data-seats"] = Convert.ToString(count["Sits"]);
            if (Convert.ToString(count["Withdrawn"]) == "Yes") e.Row.Attributes["data-withdrawn"] = "1";
        }

        string status = DataBinder.Eval(e.Row.DataItem, "ElectionStatus")?.ToString();
        bool isClosed = status == "Closed";

        var btnEdit = e.Row.FindControl("btnEdit") as LinkButton;
        var btnDelete = e.Row.FindControl("btnDelete") as LinkButton;

        if (btnEdit != null) btnEdit.Visible = !isClosed;
        if (btnDelete != null) btnDelete.Visible = !isClosed;
    }

    protected void gvContributor_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string contributorId = e.CommandArgument.ToString();

        switch (e.CommandName)
        {
            case "EditContributor":
                Response.Redirect("~/Admin/MemberElectionContributorManage.aspx?id=" + Server.UrlEncode(contributorId));
                break;

            case "DeleteContributor":
                DeleteContributor(contributorId);
                break;
        }
    }

    private void DeleteContributor(string contributorId)
    {
        var electionObj = new clsElection { ElectionContributorsID = contributorId, CompanyID = CurrentCompanyId };

        if (electionObj.DeleteElectionContributor())
        {
            toastrSuccess("Contributor deleted successfully.");
            BindGrid();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(electionObj.ErrMessage) ? "Failed to delete contributor." : electionObj.ErrMessage);
        }
    }

    private void toastrSuccess(string message)
    {
        string script = $"toastr.success('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        System.Web.UI.ScriptManager.RegisterStartupScript(this, GetType(), "toastrSuccess_" + Guid.NewGuid(), script, true);
    }

    private void toastrError(string message)
    {
        string script = $"toastr.error('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        System.Web.UI.ScriptManager.RegisterStartupScript(this, GetType(), "toastrError_" + Guid.NewGuid(), script, true);
    }
}
