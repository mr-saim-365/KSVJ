using System;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class MemberChildManage : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string MemberId => Request.QueryString["id"];

    protected void Page_Load(object sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(MemberId))
        {
            Response.Redirect("~/Admin/MemberList.aspx");
            return;
        }

        if (!IsPostBack)
        {
            LoadMemberContext();
            BindMotherDropdown();
            BindBloodGroupDropdown();
            BindHusbandDetailDropdown();
            BindChildGrid();
        }
    }

    private void LoadMemberContext()
    {
        var memberObj = new clsmembers { MemberID = MemberId, CompanyID = CurrentCompanyId };

        if (!memberObj.LoadMemberMst())
        {
            toastrError(memberObj.ErrMessage);
            return;
        }

        litMembershipNo.Text = memberObj.MemberShipNo;
        litMemberName.Text = memberObj.MemberName;
        litFatherName.Text = memberObj.MemberFatherName;
        litFamilyName.Text = ResolveFamilyName(memberObj.FamilyID);
    }

    private string ResolveFamilyName(string familyId)
    {
        var memberObj = new clsmembers { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (memberObj.SearchFamilyName(ref ds) && ds.Tables.Count > 0)
        {
            foreach (DataRow row in ds.Tables[0].Rows)
            {
                if (row["FamilyID"].ToString() == familyId)
                    return row["FamilyName"].ToString();
            }
        }
        return "";
    }

    private void BindMotherDropdown()
    {
        // Mother options are this member's own wife record(s).
        var memberObj = new clsmembers { MemberID = MemberId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (memberObj.SearchFamilyNameWife(ref ds) && ds.Tables.Count > 0)
            modGeneral.PopulateComboBox(ds, ddlMotherName, "MemberWifeID", "WifeName", "Select Mother Name");
    }

    private void BindBloodGroupDropdown()
    {
        var memberObj = new clsmembers();
        DataSet ds = new DataSet();

        if (memberObj.SearchBloodGroup(ref ds))
            modGeneral.PopulateComboBox(ds, ddlChildBloodGroup, "BloodGroupID", "BloodGroup", "Select Blood Group");
    }

    private void BindHusbandDetailDropdown()
    {
        var memberObj = new clsmembers { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();



            if (memberObj.LoadMemberDropDown(ref ds) && ds.Tables.Count > 0)
            {
                modGeneral.PopulateComboBox(ds, ddlHusbandDetail, "MemberID", "MemberWithFamilyName", "Select Husband Name");
            }


    }

    private void BindChildGrid()
    {
        var memberObj = new clsmembers { MemberID = MemberId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (!memberObj.SearchFamilyChildDet(ref ds))
        {
            toastrError(memberObj.ErrMessage);
            return;
        }

        gvChildDet.DataSource = (ds.Tables.Count > 0) ? ds.Tables[0] : null;
        gvChildDet.DataBind();
    }

    protected void ddlChildGender_SelectedIndexChanged(object sender, EventArgs e)
    {
        bool isFemale = ddlChildGender.SelectedValue == "1";
        husbandCheckbox.Visible = isFemale;

        if (!isFemale)
        {
            chkHusbandIsMember.Checked = false;
            pnlHusbandIsMember.Visible = false;
            ddlHusbandDetail.SelectedValue = "0";
        }
    }

    protected void gvChildDet_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;

        // Matches original behavior: once a male child has already been made
        // into his own member (ChildMemberShipNo1 populated), this record can
        // no longer be edited or deleted from here - that's now his own
        // member record, managed through the Member pages instead.
        string childMembershipNo = DataBinder.Eval(e.Row.DataItem, "ChildMemberShipNo1")?.ToString();
        string gender = DataBinder.Eval(e.Row.DataItem, "Genders")?.ToString();
        int age18 = 0;
        int.TryParse(DataBinder.Eval(e.Row.DataItem, "Age18")?.ToString(), out age18);

        bool alreadyMember = !string.IsNullOrEmpty(childMembershipNo);

        if (alreadyMember && gender == "Male")
        {
            (e.Row.FindControl("btnEdit") as LinkButton).Enabled = false;
            (e.Row.FindControl("btnDelete") as LinkButton).Visible = false;
        }

        // Make Member / Link Member: only for male children, 18+, not already
        // converted - matches the original grid's row-level visibility rules
        // and the make_member SP's own Gender=0 AND age18>=18 requirement.
        bool eligibleForConversion = gender == "Male" && age18 >= 18 && !alreadyMember;
        (e.Row.FindControl("btnMakeMember") as LinkButton).Visible = eligibleForConversion;
        (e.Row.FindControl("btnLinkMember") as LinkButton).Visible = eligibleForConversion;
    }

    protected void gvChildDet_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string childId = e.CommandArgument.ToString();

        switch (e.CommandName)
        {
            case "EditChild":
                LoadChildForEdit(childId);
                break;

            case "DeleteChild":
                DeleteChild(childId);
                break;

            case "MakeMember":
                MakeMember(childId);
                break;

            case "OpenLinkMember":
                OpenLinkMemberModal(childId);
                break;

            case "OpenEducation":
                // NOTE: this LinkButton lives inside the GridView, which is
                // inside upContent (an UpdatePanel) - Response.Redirect
                // doesn't work reliably from an async partial postback, and
                // there's no single static button ID to register as a
                // PostBackTrigger (it's per-row). Redirecting client-side
                // instead, same fix pattern used for the Dues modal earlier.
                string eduUrl = ResolveUrl("~/Admin/MemberEducationManage.aspx?id=" + Server.UrlEncode(MemberId) + "&childId=" + Server.UrlEncode(childId));
                System.Web.UI.ScriptManager.RegisterStartupScript(
                    this, GetType(), "goToEducation_" + Guid.NewGuid(),
                    $"window.location.href='{eduUrl}';", true);
                break;
        }
    }

    private void ClearForm()
    {
        hdnChildId.Value = "";
        txtChildName.Text = "";
        txtBFormNo.Text = "";
        txtChildDOB.Text = "";
        txtChildDeathOn.Text = "";
        txtGraveNumber.Text = "";
        ddlChildGender.SelectedValue = "";
        ddlChildBloodGroup.SelectedValue = "0";
        ddlMotherName.SelectedValue = "0";
        ddlMaritalStatus.SelectedValue = "0";
        ddlHusbandDetail.SelectedValue = "0";
        chkHusbandIsMember.Checked = false;
        pnlHusbandIsMember.Visible = false;
        husbandCheckbox.Visible = false;   
        litFormTitle.Text = "Add Child / Dependent";
    }

    protected void btnAddNew_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlChildForm.Visible = true;
    }

    protected void btnFormCancel_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlChildForm.Visible = false;
    }

    protected void chkHusbandIsMember_CheckedChanged(object sender, EventArgs e)
    {
        pnlHusbandIsMember.Visible = chkHusbandIsMember.Checked;
        if (!chkHusbandIsMember.Checked)
            ddlHusbandDetail.SelectedValue = "0";
    }

    private void LoadChildForEdit(string childId)
    {
        var memberObj = new clsmembers { MemberChildID = childId, CompanyID = CurrentCompanyId };

        if (!memberObj.LoadChildDet())
        {
            toastrError(memberObj.ErrMessage);
            return;
        }

        ClearForm();

        hdnChildId.Value = memberObj.MemberChildID;
        litFormTitle.Text = "Edit Child / Dependent";
        txtChildName.Text = memberObj.ChildName;
        txtBFormNo.Text = memberObj.BFormNo;
        txtChildDOB.Text = memberObj.ChildDOB;
        txtChildDeathOn.Text = memberObj.ChildDeathOn;
        txtGraveNumber.Text = memberObj.GraveNumber;

        SetDropdownIfExists(ddlChildGender, memberObj.ChildGender);
        SetDropdownIfExists(ddlChildBloodGroup, memberObj.ChildBloodGroupID);
        SetDropdownIfExists(ddlMotherName, memberObj.MemberWifeID);
        SetDropdownIfExists(ddlMaritalStatus, memberObj.MartialStatus);

        bool isHusbandMember = memberObj.IsHusbandMember == "1";
        chkHusbandIsMember.Checked = isHusbandMember;
        pnlHusbandIsMember.Visible = isHusbandMember;
        if (isHusbandMember)
            SetDropdownIfExists(ddlHusbandDetail, memberObj.HusbandId);

        husbandCheckbox.Visible = memberObj.ChildGender == "1";

        pnlChildForm.Visible = true;
    }

    private static void SetDropdownIfExists(DropDownList ddl, string value)
    {
        if (string.IsNullOrEmpty(value)) return;
        var item = ddl.Items.FindByValue(value);
        if (item != null) ddl.SelectedValue = value;
    }

    private static string NullIfZero(string val)
    {
        return val == "0" ? "" : val;
    }

    protected void btnSaveChild_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid)
            return;

        if (chkHusbandIsMember.Checked && ddlHusbandDetail.SelectedValue == "0")
        {
            toastrError("Please select the Husband from the member list, or uncheck 'Husband is a member too'.");
            return;
        }

        var memberObj = new clsmembers
        {
            MemberID = MemberId,
            CompanyID = CurrentCompanyId,
            ChildName = txtChildName.Text.Trim(),
            ChildGender = ddlChildGender.SelectedValue,
            ChildDOB = txtChildDOB.Text,
            BFormNo = txtBFormNo.Text.Trim(),
            MemberWifeID = NullIfZero(ddlMotherName.SelectedValue),
            ChildBloodGroupID = NullIfZero(ddlChildBloodGroup.SelectedValue),
            MartialStatus = ddlMaritalStatus.SelectedValue,
            ChildDeathOn = txtChildDeathOn.Text,
            GraveNumber = txtGraveNumber.Text.Trim(),
            IsHusbandMember = chkHusbandIsMember.Checked ? "1" : "0",
            HusbandId = chkHusbandIsMember.Checked ? NullIfZero(ddlHusbandDetail.SelectedValue) : ""
        };

        bool success;
        bool isEdit = !string.IsNullOrEmpty(hdnChildId.Value);

        if (isEdit)
        {
            memberObj.MemberChildID = hdnChildId.Value;
            success = memberObj.UpdateChildDet();
        }
        else
        {
            success = memberObj.InsertChildDet();
        }

        if (!success)
        {
            toastrError(string.IsNullOrEmpty(memberObj.ErrMessage) ? "Failed to save record." : memberObj.ErrMessage);
            return;
        }

        toastrSuccess(isEdit ? "Record updated successfully." : "Record added successfully.");
        ClearForm();
        pnlChildForm.Visible = false;
        BindChildGrid();
    }

    private void MakeMember(string childId)
    {
        // FamilyID/DughterOfJamat/Status are inherited from the parent member,
        // matching the original ("Make Member" was a one-click action on the
        // parent's own Child grid with no separate form).
        var parentObj = new clsmembers { MemberID = MemberId, CompanyID = CurrentCompanyId };
        if (!parentObj.LoadMemberMst())
        {
            toastrError(parentObj.ErrMessage);
            return;
        }

        var childObj = new clsmembers
        {
            MemberID = MemberId,
            MemberChildID = childId,
            CompanyID = CurrentCompanyId,
            FamilyID = parentObj.FamilyID,
            DughterOfJamat = parentObj.DughterOfJamat,
            Status = "0",
            MartialStatus = parentObj.MartialStatus,
            TransDate = DateTime.Now.ToString(modGeneral.SHORTDATEFORMATDISPLAY)
        };

        if (childObj.MakeMember())
        {
            toastrSuccess("Member created successfully for this child.");
            BindChildGrid();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(childObj.ErrMessage) ? "Failed to make member." : childObj.ErrMessage);
        }
    }

    private void OpenLinkMemberModal(string childId)
    {
        hdnLinkChildId.Value = childId;

        var memberObj = new clsmembers { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (memberObj.LoadMemberIDDataSet(ref ds) && ds.Tables.Count > 0)
            modGeneral.PopulateComboBox(ds, ddlLinkMemberNo, "MemberID", "MemberWithFamilyName", "Select Member");

        System.Web.UI.ScriptManager.RegisterStartupScript(
            this, GetType(), "showLinkMember_" + Guid.NewGuid(), "showLinkMemberModal();", true);
    }

    protected void btnConfirmLink_Click(object sender, EventArgs e)
    {
        if (ddlLinkMemberNo.SelectedValue == "0")
        {
            toastrError("Please select a member to link.");
            return;
        }

        var childObj = new clsmembers
        {
            MemberID = MemberId,
            MemberChildID = hdnLinkChildId.Value,
            CompanyID = CurrentCompanyId,
            SonMemberShipID = ddlLinkMemberNo.SelectedValue,
            TransDate = DateTime.Now.ToString(modGeneral.SHORTDATEFORMATDISPLAY)
        };

        if (childObj.LinkMember())
        {
            toastrSuccess("Member linked successfully.");
            BindChildGrid();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(childObj.ErrMessage) ? "Failed to link member." : childObj.ErrMessage);
        }
    }

    private void DeleteChild(string childId)
    {
        var memberObj = new clsmembers { MemberChildID = childId, CompanyID = CurrentCompanyId };

        if (memberObj.DeleteChildDet())
        {
            toastrSuccess("Record deleted successfully.");
            BindChildGrid();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(memberObj.ErrMessage) ? "Failed to delete record." : memberObj.ErrMessage);
        }
    }

    protected void btnBack_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/MemberManage.aspx?id=" + Server.UrlEncode(MemberId));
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
