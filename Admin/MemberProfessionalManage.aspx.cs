using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class MemberProfessionalManage : System.Web.UI.Page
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
            BindProfessionalGrid();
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

    private void BindProfessionalGrid()
    {
        var proObj = new clsmemberProfessionalDetail { MemberID = MemberId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (!proObj.LoadMemberProfessionalDetDataSet(ref ds))
        {
            toastrError(proObj.ErrMessage);
            return;
        }

        gvProfessionalDet.DataSource = (ds.Tables.Count > 0) ? ds.Tables[0] : null;
        gvProfessionalDet.DataBind();
    }

    protected void gvProfessionalDet_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string proId = e.CommandArgument.ToString();

        switch (e.CommandName)
        {
            case "EditPro":
                LoadProForEdit(proId);
                break;

            case "DeletePro":
                DeletePro(proId);
                break;
        }
    }

    private void ClearForm()
    {
        hdnProId.Value = "";
        txtCompanyName.Text = "";
        txtCurrentPosition.Text = "";
        ddlProfession.SelectedValue = "0";
        ddlProfessionalExp.SelectedValue = "0";
        ddlEmploymentStatus.SelectedValue = "0";
        litFormTitle.Text = "Add Professional Record";
    }

    protected void btnAddNew_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlProForm.Visible = true;
    }

    protected void btnFormCancel_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlProForm.Visible = false;
    }

    private void LoadProForEdit(string proId)
    {
        var proObj = new clsmemberProfessionalDetail { MemberProID = proId, MemberID = MemberId, CompanyID = CurrentCompanyId };

        if (!proObj.LoadMemberProfessionalDet())
        {
            toastrError(proObj.ErrMessage);
            return;
        }

        ClearForm();

        hdnProId.Value = proObj.MemberProID;
        litFormTitle.Text = "Edit Professional Record";
        txtCompanyName.Text = proObj.CompanyName;
        txtCurrentPosition.Text = proObj.CurrentPosition;

        SetDropdownIfExists(ddlProfession, proObj.CurrentProfession);
        SetDropdownIfExists(ddlProfessionalExp, proObj.ProfessionalExperience);
        SetDropdownIfExists(ddlEmploymentStatus, proObj.EmployeeUnEmployeed);

        pnlProForm.Visible = true;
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

    protected void btnSavePro_Click(object sender, EventArgs e)
    {
        var proObj = new clsmemberProfessionalDetail
        {
            CompanyID = CurrentCompanyId,
            MemberID = MemberId,
            CurrentProfession = NullIfZero(ddlProfession.SelectedValue),
            CompanyName = txtCompanyName.Text.Trim(),
            CurrentPosition = txtCurrentPosition.Text.Trim(),
            ProfessionalExperience = NullIfZero(ddlProfessionalExp.SelectedValue),
            EmployeeUnEmployeed = NullIfZero(ddlEmploymentStatus.SelectedValue)
        };

        bool success;
        bool isEdit = !string.IsNullOrEmpty(hdnProId.Value);

        if (isEdit)
        {
            proObj.MemberProID = hdnProId.Value;
            success = proObj.UpdateMemberProfessionalDet();
        }
        else
        {
            success = proObj.InsertMemberProfessionalDet();
        }

        if (!success)
        {
            toastrError(string.IsNullOrEmpty(proObj.ErrMessage) ? "Failed to save record." : proObj.ErrMessage);
            return;
        }

        toastrSuccess(isEdit ? "Record updated successfully." : "Record added successfully.");
        ClearForm();
        pnlProForm.Visible = false;
        BindProfessionalGrid();
    }

    private void DeletePro(string proId)
    {
        var proObj = new clsmemberProfessionalDetail { MemberProID = proId };

        if (proObj.DeleteMemberProfessionalDet())
        {
            toastrSuccess("Record deleted successfully.");
            BindProfessionalGrid();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(proObj.ErrMessage) ? "Failed to delete record." : proObj.ErrMessage);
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
