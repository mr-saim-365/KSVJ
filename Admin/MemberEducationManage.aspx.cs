using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class MemberEducationManage : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string MemberId => Request.QueryString["id"];
    private string ChildId => Request.QueryString["childId"];
    private bool IsChildContext => !string.IsNullOrEmpty(ChildId);

    protected void Page_Load(object sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(MemberId))
        {
            Response.Redirect("~/Admin/MemberList.aspx");
            return;
        }

        if (!IsPostBack)
        {
            LoadContext();
            BindHighestQualificationDropdown();
            BindAreaOfSpecializationDropdown();
            BindEducationGrid();
        }
    }

    private void LoadContext()
    {
        var memberObj = new clsmembers { MemberID = MemberId, CompanyID = CurrentCompanyId };

        if (!memberObj.LoadMemberMst())
        {
            toastrError(memberObj.ErrMessage);
            return;
        }

        litMembershipNo.Text = memberObj.MemberShipNo;
        litFamilyName.Text = ResolveFamilyName(memberObj.FamilyID);

        if (IsChildContext)
        {
            var childObj = new clsmembers { MemberChildID = ChildId, CompanyID = CurrentCompanyId };
            if (childObj.LoadChildDet())
            {
                litContextName.Text = childObj.ChildName;
                litContextSubtitle.Text = "Education records for this child/dependent";
            }
        }
        else
        {
            litContextName.Text = memberObj.MemberName;
            litContextSubtitle.Text = "The member's own education records";
        }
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

    private void BindHighestQualificationDropdown()
    {
        var surveyObj = new clsmemberSurveyAndContact { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (surveyObj.LoadHQ(ref ds))
            modGeneral.PopulateComboBoxDash(ds, ddlHighestQualification, "HQID", "HighestQualification", "Select");
    }

    private void BindAreaOfSpecializationDropdown()
    {
        var surveyObj = new clsmemberSurveyAndContact { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (surveyObj.LoadHQSP(ref ds))
            modGeneral.PopulateComboBoxDash(ds, ddlAreaOfSpecialization, "HQSPID", "AreaOfSpecialization", "Select");
    }

    private void BindEducationGrid()
    {
        var eduObj = new clsmemberEducationDetail { MemberID = MemberId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();
        bool loaded;

        if (IsChildContext)
        {
            eduObj.MemberChildId = ChildId;

            loaded = eduObj.LoadMemberEducationDetDataSetChild(ref ds);
        }
        else
        {
            loaded = eduObj.LoadMemberEducationDetDataSetMember(ref ds);
        }

        if (!loaded)
        {
            toastrError(eduObj.ErrMessage);
            return;
        }

        gvEducationDet.DataSource = (ds.Tables.Count > 0) ? ds.Tables[0] : null;
        gvEducationDet.DataBind();
    }

    protected void gvEducationDet_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string eduId = e.CommandArgument.ToString();

        switch (e.CommandName)
        {
            case "EditEdu":
                LoadEduForEdit(eduId);
                break;

            case "DeleteEdu":
                DeleteEdu(eduId);
                break;
        }
    }

    private void ClearForm()
    {
        hdnEduId.Value = "";
        txtInstitute.Text = "";
        txtDegreeTitle.Text = "";
        txtDegreeCompleteInYear.Text = "";
        txtTotalMarks.Text = "";
        txtObtainMarks.Text = "";
        txtPercentage.Text = "";
        txtDescription.Text = "";
        ddlAcademicYear.SelectedValue = "0";
        ddlHighestQualification.SelectedValue = "";
        ddlAreaOfSpecialization.SelectedValue = "";
        ddlDegreeComplete.SelectedValue = "0";
        litFormTitle.Text = "Add Education Record";
    }

    protected void btnAddNew_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlEduForm.Visible = true;
    }

    protected void btnFormCancel_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlEduForm.Visible = false;
    }

    private void LoadEduForEdit(string eduId)
    {
        var eduObj = new clsmemberEducationDetail { MemberEduID = eduId, MemberID = MemberId, CompanyID = CurrentCompanyId };

        if (!eduObj.LoadMemberEducationDet())
        {
            toastrError(eduObj.ErrMessage);
            return;
        }

        ClearForm();

        hdnEduId.Value = eduObj.MemberEduID;
        litFormTitle.Text = "Edit Education Record";
        txtInstitute.Text = eduObj.Institute;
        txtDegreeTitle.Text = eduObj.DegreeTitle;
        txtDegreeCompleteInYear.Text = eduObj.DegreeCompleteInYear;
        txtTotalMarks.Text = eduObj.TotalMarks;
        txtObtainMarks.Text = eduObj.ObtainMarks;
        txtPercentage.Text = eduObj.Percentage;
        txtDescription.Text = eduObj.Description;

        SetDropdownIfExists(ddlAcademicYear, eduObj.AcademicYear);
        SetDropdownIfExists(ddlHighestQualification, eduObj.HighestQualificationID);
        SetDropdownIfExists(ddlAreaOfSpecialization, eduObj.AreaofSpecializationID);
        SetDropdownIfExists(ddlDegreeComplete, eduObj.DegreeComplete);

        pnlEduForm.Visible = true;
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

    protected void btnSaveEdu_Click(object sender, EventArgs e)
    {
        var eduObj = new clsmemberEducationDetail
        {
            CompanyID = CurrentCompanyId,
            MemberID = MemberId,
            MemberChildId = IsChildContext ? ChildId : "",
            AcademicYear = NullIfZero(ddlAcademicYear.SelectedValue),
            HighestQualificationID = ddlHighestQualification.SelectedValue,
            AreaofSpecializationID = ddlAreaOfSpecialization.SelectedValue,
            Institute = txtInstitute.Text.Trim(),
            DegreeTitle = txtDegreeTitle.Text.Trim(),
            DegreeComplete = NullIfZero(ddlDegreeComplete.SelectedValue),
            DegreeCompleteInYear = txtDegreeCompleteInYear.Text.Trim(),
            TotalMarks = txtTotalMarks.Text.Trim(),
            ObtainMarks = txtObtainMarks.Text.Trim(),
            Percentage = txtPercentage.Text.Trim(),
            Description = txtDescription.Text.Trim()
        };

        bool success;
        bool isEdit = !string.IsNullOrEmpty(hdnEduId.Value);

        if (isEdit)
        {
            eduObj.MemberEduID = hdnEduId.Value;
            success = eduObj.UpdateMemberEducationDet();
        }
        else
        {
            success = eduObj.InsertMemberEducationDet();
        }

        if (!success)
        {
            toastrError(string.IsNullOrEmpty(eduObj.ErrMessage) ? "Failed to save record." : eduObj.ErrMessage);
            return;
        }

        toastrSuccess(isEdit ? "Record updated successfully." : "Record added successfully.");
        ClearForm();
        pnlEduForm.Visible = false;
        BindEducationGrid();
    }

    private void DeleteEdu(string eduId)
    {
        var eduObj = new clsmemberEducationDetail { MemberEduID = eduId };

        if (eduObj.DeleteMemberEducationDet())
        {
            toastrSuccess("Record deleted successfully.");
            BindEducationGrid();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(eduObj.ErrMessage) ? "Failed to delete record." : eduObj.ErrMessage);
        }
    }

    protected void btnBack_Click(object sender, EventArgs e)
    {
        if (IsChildContext)
            Response.Redirect("~/Admin/MemberChildManage.aspx?id=" + Server.UrlEncode(MemberId));
        else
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
