using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class MemberCategoryManage : System.Web.UI.Page
{
    private string CurrentUserId => Session["UserId"]?.ToString();

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindGrid();
        }
    }

    /// <summary>
    /// FIX: gvCategory and pnlCategoryForm share one UpdatePanel, so ANY
    /// partial postback from ANY control in that panel (e.g. btnAddNew_Click,
    /// which never calls BindGrid) still re-renders the grid's markup from
    /// ViewState - but TableSection is a render-time property, not something
    /// ViewState preserves, so the header silently lost its &lt;thead&gt;
    /// wrapping on any postback that didn't happen to call BindGrid. That's
    /// exactly the structural mismatch that kept breaking DataTables.
    /// PreRender fires before every single render, regardless of what
    /// triggered the postback, so this guarantees it's always correct.
    /// </summary>
    protected void Page_PreRender(object sender, EventArgs e)
    {
        if (gvCategory.Visible && gvCategory.Rows.Count > 0)
        {
            gvCategory.HeaderRow.TableSection = TableRowSection.TableHeader;
        }
    }

    private void BindGrid()
    {
        var categoryObj = new clsmemberCategory();
        DataSet ds = new DataSet();

        if (!categoryObj.LoadCategories(ref ds))
        {
            toastrError(categoryObj.ErrMessage);
            ShowEmptyState();
            return;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            ShowEmptyState();
            return;
        }

        pnlEmpty.Visible = false;
        gvCategory.Visible = true;
        gvCategory.DataSource = ds.Tables[0];
        gvCategory.DataBind();
    }

    /// <summary>
    /// GridView still renders a collapsed single-cell row whenever it's bound
    /// to zero rows, even with EmptyDataText="" - an empty string still
    /// counts as "set". The robust fix is to not let the grid render into the
    /// DOM at all when there's nothing to show - hide it entirely and let
    /// pnlEmpty do the messaging instead.
    /// </summary>
    private void ShowEmptyState()
    {
        pnlEmpty.Visible = true;
        gvCategory.Visible = false;
        gvCategory.DataSource = null;
        gvCategory.DataBind();
    }

    protected void gvCategory_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string categoryId = e.CommandArgument.ToString();

        switch (e.CommandName)
        {
            case "EditCategory":
                LoadCategoryForEdit(categoryId);
                break;

            case "DeleteCategory":
                DeleteCategory(categoryId);
                break;
        }
    }

    private void ClearForm()
    {
        hdnCategoryId.Value = "";
        txtCategory.Text = "";
        chkIsFeeStructure.Checked = false;
        litFormTitle.Text = "Add Category";
    }

    protected void btnAddNew_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlCategoryForm.Visible = true;
    }

    protected void btnFormCancel_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlCategoryForm.Visible = false;
    }

    private void LoadCategoryForEdit(string categoryId)
    {
        var categoryObj = new clsmemberCategory { CategoryID = categoryId };

        if (!categoryObj.LoadCategory())
        {
            toastrError(categoryObj.ErrMessage);
            return;
        }

        ClearForm();

        hdnCategoryId.Value = categoryObj.CategoryID;
        litFormTitle.Text = "Edit Category";
        txtCategory.Text = categoryObj.Category;
        chkIsFeeStructure.Checked = categoryObj.IsFeeStructure == "1";

        pnlCategoryForm.Visible = true;
    }

    protected void btnSaveCategory_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid)
            return;

        var categoryObj = new clsmemberCategory
        {
            Category = txtCategory.Text.Trim(),
            IsFeeStructure = chkIsFeeStructure.Checked ? "1" : "0"
        };

        bool success;
        bool isEdit = !string.IsNullOrEmpty(hdnCategoryId.Value);

        if (isEdit)
        {
            categoryObj.CategoryID = hdnCategoryId.Value;
            categoryObj.LastUpdateBy = CurrentUserId;
            success = categoryObj.UpdateCategory();
        }
        else
        {
            categoryObj.CreatedBy = CurrentUserId;
            success = categoryObj.InsertCategory();
        }

        if (!success)
        {
            toastrError(string.IsNullOrEmpty(categoryObj.ErrMessage) ? "Failed to save category." : categoryObj.ErrMessage);
            return;
        }

        toastrSuccess(isEdit ? "Category updated successfully." : "Category added successfully.");
        ClearForm();
        pnlCategoryForm.Visible = false;
        BindGrid();
    }

    private void DeleteCategory(string categoryId)
    {
        var categoryObj = new clsmemberCategory { CategoryID = categoryId };

        if (categoryObj.DeleteCategory())
        {
            toastrSuccess("Category deleted successfully.");
            BindGrid();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(categoryObj.ErrMessage) ? "Failed to delete category." : categoryObj.ErrMessage);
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