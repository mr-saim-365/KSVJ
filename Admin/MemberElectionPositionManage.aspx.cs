using System;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class MemberElectionPositionManage : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindElectionYearDropdowns();
            BindGrid();
        }
    }


    protected void Page_PreRender(object sender, EventArgs e)
    {
        if (gvPosition.Visible && gvPosition.Rows.Count > 0)
        {
            gvPosition.HeaderRow.TableSection = TableRowSection.TableHeader;
        }
    }

    private void BindElectionYearDropdowns()
    {
        var electionObj = new clsElection { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (electionObj.LoadElectionYearActive(ref ds) && ds.Tables.Count > 0)
        {
            modGeneral.PopulateComboBox(ds, ddlElectionYearSearch, "ElectionYearID", "ElectionYear", "All Election Years");
            modGeneral.PopulateComboBox(ds, ddlElectionYear, "ElectionYearID", "ElectionYear", "Select Election Year");
        }
    }


    private void BindGrid()
    {
        var electionObj = new clsElection { ElectionYearID = ddlElectionYearSearch.SelectedValue };
        DataSet ds = new DataSet();

        if (!electionObj.SearchElectionPosition(ref ds))
        {
            toastrError(electionObj.ErrMessage);
            ShowEmptyState();
            return;
        }


        gvPosition.Visible = false;
        gvPosition.Visible = true;
        // newest election year first, positions in their own order
        DataView rows = null;
        if (ds.Tables.Count > 0)
        {
            rows = ds.Tables[0].DefaultView;
            rows.Sort = "ElectionYear DESC, OrderID ASC, ElectionPositionID ASC";
        }
        gvPosition.DataSource = rows;
        gvPosition.DataBind();


    }

    private void ShowEmptyState()
    {
        pnlPositionForm.Visible = true;
        gvPosition.Visible = false;
        gvPosition.DataSource = null;
        gvPosition.DataBind();
    }


    protected void btnSearch_Click(object sender, EventArgs e)
    {
        BindGrid();
    }

    /// <summary>
    /// Locks Edit/Delete once the election year is Closed (fixed - the
    /// original SQL computed this backwards; see chat for the ElectionStatus
    /// fix in sp_tb_Election_Position_search).
    /// </summary>
    protected void gvPosition_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;

        e.Row.Attributes["data-year"] = Convert.ToString(DataBinder.Eval(e.Row.DataItem, "ElectionYear"));

        string status = DataBinder.Eval(e.Row.DataItem, "ElectionStatus")?.ToString();
        bool isClosed = status == "Closed";

        var btnEdit = e.Row.FindControl("btnEdit") as LinkButton;
        var btnDelete = e.Row.FindControl("btnDelete") as LinkButton;

        if (btnEdit != null) btnEdit.Visible = !isClosed;
        if (btnDelete != null) btnDelete.Visible = !isClosed;
    }

    protected void gvPosition_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string positionId = e.CommandArgument.ToString();

        switch (e.CommandName)
        {
            case "EditPosition":
                LoadPositionForEdit(positionId);
                break;

            case "DeletePosition":
                DeletePosition(positionId);
                break;
        }
    }

    private DataTable PositionNames()
    {
        var ds = new DataSet();
        return new clsPositionList().Load(CurrentCompanyId, ref ds) ? ds.Tables[0] : new DataTable();
    }

    private void BindPositionNames()
    {
        ddlPositionName.Items.Clear();
        ddlPositionName.Items.Add(new ListItem("Select Position", ""));

        foreach (DataRow row in PositionNames().Rows)
        {
            string name = Convert.ToString(row["PositionName"]);
            ddlPositionName.Items.Add(new ListItem(name, name));
        }
    }

    // picking a name fills in its usual number of seats
    protected void ddlPositionName_Changed(object sender, EventArgs e)
    {
        foreach (DataRow row in PositionNames().Rows)
        {
            if (Convert.ToString(row["PositionName"]) == ddlPositionName.SelectedValue)
                txtNoOfSeats.Text = Convert.ToString(row["Sits"]);
        }
    }

    private void ClearForm()
    {
        hdnPositionId.Value = "";
        BindPositionNames();
        txtNoOfSeats.Text = "";
        ddlElectionYear.SelectedValue = "0";
        ddlVotingRequired.SelectedValue = "1";
        litFormTitle.Text = "Add Position/Sit";
    }

    protected void btnAddNew_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlPositionForm.Visible = true;
    }

    protected void btnFormCancel_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlPositionForm.Visible = false;
    }

    private void LoadPositionForEdit(string positionId)
    {
        var electionObj = new clsElection { ElectionPositionID = positionId };

        if (!electionObj.LoadElectionPosition())
        {
            toastrError(electionObj.ErrMessage);
            return;
        }

        ClearForm();

        hdnPositionId.Value = electionObj.ElectionPositionID;
        litFormTitle.Text = "Edit Position/Sit";
        // a name used earlier but no longer in the list stays selectable for this record
        string name = (electionObj.NominationFor ?? "").Trim();
        if (ddlPositionName.Items.FindByValue(name) == null) ddlPositionName.Items.Add(new ListItem(name, name));
        ddlPositionName.SelectedValue = name;
        txtNoOfSeats.Text = electionObj.Sits;

        SetDropdownIfExists(ddlElectionYear, electionObj.ElectionYearID);

        // VotingRequired's underlying column type isn't confirmed (could be a
        // SQL bit column, which ADO.NET returns as "True"/"False" text, or a
        // plain varchar "0"/"1") - handle both rather than assuming one.
        string votingRaw = electionObj.VotingRequired;
        ddlVotingRequired.SelectedValue = (votingRaw == "False" || votingRaw == "0") ? "0" : "1";

        pnlPositionForm.Visible = true;
    }

    private static void SetDropdownIfExists(DropDownList ddl, string value)
    {
        if (string.IsNullOrEmpty(value)) return;
        var item = ddl.Items.FindByValue(value);
        if (item != null) ddl.SelectedValue = value;
    }

    protected void btnSavePosition_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid)
            return;

        if (ddlElectionYear.SelectedValue == "0")
        {
            toastrError("Please select an Election Year.");
            return;
        }

        if (ddlPositionName.SelectedValue.Length == 0)
        {
            toastrError("Please select the position name.");
            return;
        }

        var electionObj = new clsElection
        {
            NominationFor = ddlPositionName.SelectedValue,
            Sits = txtNoOfSeats.Text.Trim(),
            ElectionYearID = ddlElectionYear.SelectedValue,
            VotingRequired = ddlVotingRequired.SelectedValue
        };

        bool success;
        bool isEdit = !string.IsNullOrEmpty(hdnPositionId.Value);

        if (isEdit)
        {
            electionObj.ElectionPositionID = hdnPositionId.Value;
            success = electionObj.UpdateElectionPosition();
        }
        else
        {
            success = electionObj.InsertElectionPosition();
        }

        if (!success)
        {
            toastrError(string.IsNullOrEmpty(electionObj.ErrMessage) ? "Failed to save position." : electionObj.ErrMessage);
            return;
        }

        foreach (DataRow row in PositionNames().Rows)
        {
            if (Convert.ToString(row["PositionName"]) == ddlPositionName.SelectedValue)
                new clsPositionList().SetOrder(electionObj.ElectionPositionID, Convert.ToInt32(row["OrderID"]));
        }

        toastrSuccess(isEdit ? "Position updated successfully." : "Position added successfully.");
        ClearForm();
        pnlPositionForm.Visible = false;
        BindGrid();
    }

    private void DeletePosition(string positionId)
    {
        var electionObj = new clsElection { ElectionPositionID = positionId };

        if (electionObj.DeleteElectionPosition())
        {
            toastrSuccess("Position deleted successfully.");
            BindGrid();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(electionObj.ErrMessage) ? "Failed to delete position." : electionObj.ErrMessage);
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
