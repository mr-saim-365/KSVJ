using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class MemberElectionContributorManage : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();

    private string ContributorIdParam => Request.QueryString["id"];
    private bool IsEditMode => !string.IsNullOrEmpty(ContributorIdParam);

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindElectionYearDropdown();
            BindMemberPickerDropdowns();

            if (IsEditMode)
            {
                litPageTitle.Text = "Edit Contributor";
                LoadContributorForEdit(ContributorIdParam);
            }
            else
            {
                litPageTitle.Text = "Add Contributor";
            }
        }
    }

    // ---- Dropdown binding ----

    private void BindElectionYearDropdown()
    {
        var electionObj = new clsElection { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (electionObj.LoadElectionYearActive(ref ds) && ds.Tables.Count > 0)
        {
            modGeneral.PopulateComboBox(ds, ddlElectionYear, "ElectionYearID", "ElectionYear", "Select Election Year");
        }
    }

    private void BindMemberPickerDropdowns()
    {
        var memberObj = new clsmembers { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (memberObj.LoadMemberDropDown(ref ds) && ds.Tables.Count > 0)
        {
            modGeneral.PopulateComboBox(ds, ddlMemberName, "MemberID", "MemberWithFamilyName", "Select Nominee Member");
            modGeneral.PopulateComboBox(ds, ddlPurposeBy, "MemberID", "MemberWithFamilyName", "Select Proposed By");
            modGeneral.PopulateComboBox(ds, ddlSecondBy, "MemberID", "MemberWithFamilyName", "Select Second By");
        }
    }

    private void BindNomineeForDropdown(string electionYearId)
    {
        var electionObj = new clsElection { ElectionYearID = electionYearId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        ddlNomineeFor.Items.Clear();
        if (electionObj.SearchElectionPosition(ref ds) && ds.Tables.Count > 0)
        {
            modGeneral.PopulateComboBox(ds, ddlNomineeFor, "ElectionPositionID", "PositionName", "Select Nominee For");
        }
    }

    protected void ddlElectionYear_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (ddlElectionYear.SelectedValue != "0")
            BindNomineeForDropdown(ddlElectionYear.SelectedValue);
        else
            ddlNomineeFor.Items.Clear();
    }

    // ---- Load for edit ----

    private void LoadContributorForEdit(string contributorId)
    {
        var electionObj = new clsElection { ElectionContributorsID = contributorId, CompanyID = CurrentCompanyId };

        if (!electionObj.LoadElectionContributors())
        {
            toastrError(electionObj.ErrMessage);
            Response.Redirect("~/Admin/MemberElectionContributorList.aspx");
            return;
        }

        hdnContributorId.Value = electionObj.ElectionContributorsID;
        txtFilingDate.Text = electionObj.FillingDate;
        txtWithDrawDate.Text = electionObj.WithDraw;
        txtWithdrawReason.Text = electionObj.Reason;

        SetDropdownIfExists(ddlElectionYear, electionObj.ElectionYearID);

        if (ddlElectionYear.SelectedValue != "0")
            BindNomineeForDropdown(ddlElectionYear.SelectedValue);

        SetDropdownIfExists(ddlNomineeFor, electionObj.NominationFor);
        SetDropdownIfExists(ddlMemberName, electionObj.MemberID);
        SetDropdownIfExists(ddlPurposeBy, electionObj.FirstRecommendationId);
        SetDropdownIfExists(ddlSecondBy, electionObj.SecondRecommendationId);
        // Unopposed1 is "Yes"/"No"; a withdraw date means the contributor has withdrawn
        ddlStatus.SelectedValue = !string.IsNullOrEmpty(electionObj.WithDraw) ? "W"
                                : electionObj.Unopposed1 == "Yes" ? "1" : "0";
    }

    private static void SetDropdownIfExists(DropDownList ddl, string value)
    {
        if (string.IsNullOrEmpty(value)) return;
        var item = ddl.Items.FindByValue(value);
        if (item != null) ddl.SelectedValue = value;
    }

    protected void btnBack_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/MemberElectionContributorList.aspx");
    }

    // ---- Save ----

    protected void btnSave_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid)
            return;

        // Cross-field checks - not a fit for RequiredFieldValidator since
        // these compare two fields' values against each other, not check
        // for blankness. Matches the same pattern used in MemberManage.aspx's
        // DOJ/Gender cross-check.
        if (ddlMemberName.SelectedValue == ddlPurposeBy.SelectedValue)
        {
            toastrError("Please check Member & Proposed By - they cannot be the same person.");
            return;
        }
        if (ddlMemberName.SelectedValue == ddlSecondBy.SelectedValue)
        {
            toastrError("Please check Member & Second By - they cannot be the same person.");
            return;
        }
        if (ddlPurposeBy.SelectedValue == ddlSecondBy.SelectedValue)
        {
            toastrError("Please check Proposed By & Second By - they cannot be the same person.");
            return;
        }

        bool withdrawn = ddlStatus.SelectedValue == "W";

        if (withdrawn && txtWithDrawDate.Text.Trim().Length == 0)
        {
            toastrError("Please enter the withdraw date.");
            return;
        }

        var electionObj = new clsElection
        {
            FillingDate = txtFilingDate.Text,
            WithDraw = withdrawn ? txtWithDrawDate.Text : "",
            Reason = withdrawn ? txtWithdrawReason.Text.Trim() : "",
            ElectionYearID = ddlElectionYear.SelectedValue,
            MemberID = ddlMemberName.SelectedValue,
            FirstRecommendationId = ddlPurposeBy.SelectedValue,
            SecondRecommendationId = ddlSecondBy.SelectedValue,
            NominationFor = ddlNomineeFor.SelectedValue,
            Unopposed = ddlStatus.SelectedValue == "1" ? "1" : "0",
            CompanyID = CurrentCompanyId
        };

        bool success;

        if (IsEditMode)
        {
            electionObj.ElectionContributorsID = ContributorIdParam;
            success = electionObj.UpdateElectionContributors();
        }
        else
        {
            success = electionObj.InsertElectionContributors();
        }

        if (success)
        {
            toastrSuccess(IsEditMode ? "Contributor updated successfully." : "Contributor added successfully.");
            Response.Redirect("~/Admin/MemberElectionContributorList.aspx");
        }
        else
        {
            toastrError(string.IsNullOrEmpty(electionObj.ErrMessage) ? "Failed to save contributor." : electionObj.ErrMessage);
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
