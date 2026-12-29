using System;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class MemberWifeManage : System.Web.UI.Page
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
            BindFamilyDropdown();
            BindBloodGroupDropdown();

            BindWifeGrid();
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
        // Family name isn't returned directly by LoadMemberMst (only FamilyID) -
        // resolve it from the Family dropdown once bound, matching the original
        // VB's txtFamilyName which came from a separate lookup in the source page.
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

    private void BindFamilyDropdown()
    {
        var memberObj = new clsmembers { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (memberObj.SearchFamilyName(ref ds))
            modGeneral.PopulateComboBox(ds, ddlWifeFamily, "FamilyID", "FamilyName", "Select Family Name");
    }

    private void BindBloodGroupDropdown()
    {
        var memberObj = new clsmembers();
        DataSet ds = new DataSet();

        if (memberObj.SearchBloodGroup(ref ds))
            modGeneral.PopulateComboBox(ds, ddlWifeBloodGroup, "BloodGroupID", "BloodGroup", "Select Blood Group");
    }

    private void BindFatherDetailDropdown()
    {
        var memberObj = new clsmembers { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (ddlWifeFamily.SelectedValue != "0")
        {
            memberObj.FamilyID = ddlWifeFamily.SelectedValue;

            if (memberObj.LoadMemberDropDown(ref ds) && ds.Tables.Count > 0)
            {
                modGeneral.PopulateComboBox(ds, ddlFatherDetail, "MemberID", "MemberWithFamilyName", "Select Father Name");
            }


        }
        else
        {
            toastrError("Please select Family Name first.");
        }
    }

    private void ResetFatherDropdown()
    {
        ddlFatherDetail.Items.Clear();
        ddlFatherDetail.Items.Add(new ListItem("Select Father Name", "0"));
        ddlFatherDetail.SelectedValue = "0";
    }

    private void BindWifeGrid()
    {
        var memberObj = new clsmembers { MemberID = MemberId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (!memberObj.SearchFamilyNameWife(ref ds))
        {
            toastrError(memberObj.ErrMessage);
            return;
        }

        gvWifeDet.DataSource = (ds.Tables.Count > 0) ? ds.Tables[0] : null;
        gvWifeDet.DataBind();
    }

    protected void gvWifeDet_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;

        // Matches original behavior: a wife with a Death On date can no longer
        // be edited or deleted from this grid.
        string deathOn = DataBinder.Eval(e.Row.DataItem, "DeathOn")?.ToString();
        if (!string.IsNullOrEmpty(deathOn))
        {
            (e.Row.FindControl("btnEdit") as LinkButton).Visible = false;
            (e.Row.FindControl("btnDelete") as LinkButton).Visible = false;
        }
    }

    protected void gvWifeDet_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string wifeId = e.CommandArgument.ToString();

        switch (e.CommandName)
        {
            case "EditWife":
                LoadWifeForEdit(wifeId);
                break;

            case "DeleteWife":
                DeleteWife(wifeId);
                break;
        }
    }

    private void ClearForm()
    {
        hdnWifeId.Value = "";
        txtWifeName.Text = "";
        txtWifeFatherName.Text = "";
        txtWifeCell.Text = "";
        txtWifeCNIC.Text = "";
        txtWifeDOB.Text = "";
        txtWifeEmail.Text = "";
        txtMarriageDate.Text = "";
        txtWifeDeathOn.Text = "";
        txtGraveNumber.Text = "";
        ddlWifeBloodGroup.SelectedValue = "0";
        ddlWifeFamily.SelectedValue = "0";
        ddlMaritalStatus.SelectedValue = "0";
        ddlFatherDetail.SelectedValue = "0";
        chkFatherIsMember.Checked = false;
        pnlFatherIsMember.Visible = false;
        pnlFatherNotMember.Visible = true;
        litFormTitle.Text = "Add Wife";
    }

    protected void btnAddNew_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlWifeForm.Visible = true;
    }

    protected void btnFormCancel_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlWifeForm.Visible = false;
    }

    protected void chkFatherIsMember_CheckedChanged(object sender, EventArgs e)
    {
        // 1. Force uncheck if Family Name is missing
        if (chkFatherIsMember.Checked && ddlWifeFamily.SelectedValue == "0")
        {
            chkFatherIsMember.Checked = false; // Reset the checkbox
            toastrError("Please select Family Name first.");
            return; // Stop further execution
        }

        // 2. Normal logic runs only if family validation passes
        pnlFatherIsMember.Visible = chkFatherIsMember.Checked;
        pnlFatherNotMember.Visible = !chkFatherIsMember.Checked;

        if (chkFatherIsMember.Checked)
        {
            txtWifeFatherName.Text = "";
            BindFatherDetailDropdown();
        }
        else
        {
            ddlFatherDetail.SelectedValue = "0";
        }
    }


    private void LoadWifeForEdit(string wifeId)
    {
        var memberObj = new clsmembers { MemberWifeID = wifeId, CompanyID = CurrentCompanyId };

        if (!memberObj.LoadMemberWife())
        {
            toastrError(memberObj.ErrMessage);
            return;
        }

        ClearForm();

        hdnWifeId.Value = memberObj.MemberWifeID;
        litFormTitle.Text = "Edit Wife";
        txtWifeName.Text = memberObj.WifeName;
        txtWifeCell.Text = memberObj.WifeCellNo;
        txtWifeCNIC.Text = memberObj.WifeCNICNo;
        txtWifeDOB.Text = memberObj.WifeDOB;
        txtWifeEmail.Text = memberObj.WifeEmailID;
        txtWifeDeathOn.Text = memberObj.WifeDeathOn;
        txtMarriageDate.Text = memberObj.MarriageDate;
        txtGraveNumber.Text = memberObj.GraveNumber;

        SetDropdownIfExists(ddlWifeBloodGroup, memberObj.WifeBloodGroupID);
        SetDropdownIfExists(ddlWifeFamily, memberObj.WifeFamilyID);
        SetDropdownIfExists(ddlMaritalStatus, memberObj.MartialStatus);

        bool isFatherMember = memberObj.IsFatherMember == "1";
        chkFatherIsMember.Checked = isFatherMember;
        pnlFatherIsMember.Visible = isFatherMember;
        pnlFatherNotMember.Visible = !isFatherMember;

        if (isFatherMember)
        {
            BindFatherDetailDropdown();                     
            SetDropdownIfExists(ddlFatherDetail, memberObj.FatherId);
        }
        else
        {
            txtWifeFatherName.Text = memberObj.WifeFatherName;
        }

        pnlWifeForm.Visible = true;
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

    protected void btnSaveWife_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid)
            return;

        if (!chkFatherIsMember.Checked && string.IsNullOrWhiteSpace(txtWifeFatherName.Text))
        {
            toastrError("Please enter Father's Name.");
            return;
        }
        if (chkFatherIsMember.Checked && ddlFatherDetail.SelectedValue == "0")
        {
            toastrError("Please select the Father from the member list.");
            return;
        }

        var memberObj = new clsmembers
        {
            MemberID = MemberId,
            CompanyID = CurrentCompanyId,
            WifeName = txtWifeName.Text.Trim(),
            WifeCellNo = txtWifeCell.Text.Trim(),
            WifeCNICNo = txtWifeCNIC.Text.Trim(),
            WifeDOB = txtWifeDOB.Text,
            WifeEmailID = txtWifeEmail.Text.Trim(),
            WifeGenderID = ddlWifeGender.SelectedValue,
            WifeBloodGroupID = NullIfZero(ddlWifeBloodGroup.SelectedValue),
            WifeFamilyID = NullIfZero(ddlWifeFamily.SelectedValue),
            MartialStatus = ddlMaritalStatus.SelectedValue,
            MarriageDate = txtMarriageDate.Text,
            WifeDeathOn = txtWifeDeathOn.Text,
            GraveNumber = txtGraveNumber.Text.Trim(),
            IsFatherMember = chkFatherIsMember.Checked ? "1" : "0",
            FatherId = chkFatherIsMember.Checked ? NullIfZero(ddlFatherDetail.SelectedValue) : "",
            WifeFatherName = chkFatherIsMember.Checked ? "" : txtWifeFatherName.Text.Trim()
        };

        bool success;
        bool isEdit = !string.IsNullOrEmpty(hdnWifeId.Value);

        if (isEdit)
        {
            memberObj.MemberWifeID = hdnWifeId.Value;
            success = memberObj.UpdateWifeDet();
        }
        else
        {
            success = memberObj.InsertWifeDet();
        }

        if (!success)
        {
            toastrError(string.IsNullOrEmpty(memberObj.ErrMessage) ? "Failed to save wife record." : memberObj.ErrMessage);
            return;
        }

        toastrSuccess(isEdit ? "Wife record updated successfully." : "Wife record added successfully.");
        ClearForm();
        pnlWifeForm.Visible = false;
        BindWifeGrid();
    }

    private void DeleteWife(string wifeId)
    {
        var memberObj = new clsmembers { MemberWifeID = wifeId, CompanyID = CurrentCompanyId };

        if (memberObj.DeleteMemberWife())
        {
            toastrSuccess("Wife record deleted successfully.");
            BindWifeGrid();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(memberObj.ErrMessage) ? "Failed to delete wife record." : memberObj.ErrMessage);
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