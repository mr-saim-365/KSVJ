using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class MemberFamilyManage : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindGrid();
        }
    }


    protected void Page_PreRender(object sender, EventArgs e)
    {
        if (gvFamily.Visible && gvFamily.Rows.Count > 0)
        {
            gvFamily.HeaderRow.TableSection = TableRowSection.TableHeader;
        }
    }

    private void BindGrid()
    {
        var memberObj = new clsmembers
        {
            SearchText = txtSearch.Text.Trim(),
            CompanyID = CurrentCompanyId
        };

        DataSet ds = new DataSet();

        if (!memberObj.SearchFamilyList(ref ds))
        {
            toastrError(memberObj.ErrMessage);
            ShowEmptyState();
            return;
        }


        pnlFamilyForm.Visible = false;
        gvFamily.Visible = true;
        gvFamily.DataSource = (ds.Tables.Count > 0) ? ds.Tables[0] : null;
        gvFamily.DataBind();


    }

    private void ShowEmptyState()
    {
        pnlFamilyForm.Visible = true;
        gvFamily.Visible = false;
        gvFamily.DataSource = null;
        gvFamily.DataBind();
    }

    protected void btnSearch_Click(object sender, EventArgs e)
    {
        BindGrid();
    }

    protected void gvFamily_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string familyId = e.CommandArgument.ToString();

        switch (e.CommandName)
        {
            case "EditFamily":
                LoadFamilyForEdit(familyId);
                break;

            case "DeleteFamily":
                DeleteFamily(familyId);
                break;
        }
    }

    private void ClearForm()
    {
        hdnFamilyId.Value = "";
        txtFamilyCode.Text = "";
        txtFamilyName.Text = "";
        litFormTitle.Text = "Add Family";
    }

    protected void btnAddNew_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlFamilyForm.Visible = true;
    }

    protected void btnFormCancel_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlFamilyForm.Visible = false;
    }

    private void LoadFamilyForEdit(string familyId)
    {
        var memberObj = new clsmembers { FamilyID = familyId, CompanyID = CurrentCompanyId };

        if (!memberObj.LoadFamily())
        {
            toastrError(memberObj.ErrMessage);
            return;
        }

        ClearForm();

        hdnFamilyId.Value = memberObj.FamilyID;
        litFormTitle.Text = "Edit Family";
        txtFamilyCode.Text = memberObj.FamilyCode;
        txtFamilyName.Text = memberObj.FamilyName;

        pnlFamilyForm.Visible = true;
    }

    protected void btnSaveFamily_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid)
            return;

        var memberObj = new clsmembers
        {
            CompanyID = CurrentCompanyId,
            FamilyName = txtFamilyName.Text.Trim()
        };

        bool success;
        bool isEdit = !string.IsNullOrEmpty(hdnFamilyId.Value);

        if (isEdit)
        {
            memberObj.FamilyID = hdnFamilyId.Value;
            success = memberObj.UpdateFamily();
        }
        else
        {
            success = memberObj.InsertFamily();
        }

        if (!success)
        {
            toastrError(string.IsNullOrEmpty(memberObj.ErrMessage) ? "Failed to save family." : memberObj.ErrMessage);
            return;
        }

        toastrSuccess(isEdit ? "Family updated successfully." : "Family added successfully.");
        ClearForm();
        pnlFamilyForm.Visible = false;
        BindGrid();
    }

    private void DeleteFamily(string familyId)
    {
        var memberObj = new clsmembers { FamilyID = familyId, CompanyID = CurrentCompanyId };

        if (memberObj.DeleteFamily())
        {
            toastrSuccess("Family deleted successfully.");
            BindGrid();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(memberObj.ErrMessage) ? "Failed to delete family." : memberObj.ErrMessage);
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
