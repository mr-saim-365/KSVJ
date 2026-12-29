using System;

public partial class ElectionYearManage : System.Web.UI.Page
{
    private string CurrentUserId => Session["UserId"]?.ToString();

    private string ElectionYearIdParam => Request.QueryString["id"];
    private bool IsEditMode => !string.IsNullOrEmpty(ElectionYearIdParam);

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {

            if (IsEditMode)
            {
                litPageTitle.Text = "Edit Election Year";
                LoadElectionYearForEdit(ElectionYearIdParam);
            }
            else
            {
                litPageTitle.Text = "Add Election Year";
            }
        }
    }

    private void LoadElectionYearForEdit(string electionYearId)
    {
        var electionYearObj = new clsElection { ElectionYearID = electionYearId, CompanyID = Convert.ToString(Session["CompanyId"]) };

        if (!electionYearObj.LoadElectionYear())
        {
            toastrError(electionYearObj.ErrMessage);
            Response.Redirect("~/Admin/ElectionYear.aspx");
            return;
        }

        hdnElectionYearId.Value = electionYearObj.ElectionYearID;
        txtElectionYear.Text = electionYearObj.ElectionYear;
        txtElectionDate.Text = electionYearObj.ElectionDate;
        txtStartDate.Text = electionYearObj.StartDate;
        txtEndDate.Text = electionYearObj.EndDate;

        if (!string.IsNullOrEmpty(electionYearObj.Active))
        {
            // in tb_Election_Years Active = 0 means active, 1 means inactive
            bool inactive = electionYearObj.Active == "1" || electionYearObj.Active.Equals("True", StringComparison.OrdinalIgnoreCase);
            ddlStatus.SelectedValue = inactive ? "1" : "0";

            if (inactive)          // closed: view only
            {
                litPageTitle.Text = "Election Year (Closed)";
                txtElectionYear.Enabled = txtElectionDate.Enabled = txtStartDate.Enabled = txtEndDate.Enabled = false;
                ddlStatus.Enabled = false;
                btnSave.Visible = false;
            }
        }
    }

    protected void btnBack_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/ElectionYear.aspx");
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid)
            return;

        var electionYearObj = new clsElection
        {
            ElectionYear = txtElectionYear.Text.Trim(),
            ElectionDate = txtElectionDate.Text,
            StartDate = txtStartDate.Text,
            EndDate = txtEndDate.Text,
            Active = ddlStatus.SelectedValue,
            CompanyID = Convert.ToString(Session["CompanyId"]),
            LastUpdateUser = CurrentUserId
        };

        bool success;

        if (IsEditMode)
        {
            electionYearObj.ElectionYearID = ElectionYearIdParam;
            success = electionYearObj.UpdateElectionYear();
        }
        else
        {
            success = electionYearObj.InsertElectionYear();
        }

        if (success)
        {
            toastrSuccess(IsEditMode ? "Election Year updated successfully." : "Election Year created successfully.");
            Response.Redirect("~/Admin/ElectionYear.aspx");
        }
        else
        {
            toastrError(string.IsNullOrEmpty(electionYearObj.ErrMessage) ? "Failed to save Election Year." : electionYearObj.ErrMessage);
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
