using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class CompanyBranchesList : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string CurrentUserId => Session["UserId"]?.ToString();

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindGrid();
        }
    }

    private void BindGrid()
    {
        var branchObj = new clsCompanyBranches
        {
            CompanyID = CurrentCompanyId,
            SearchText = txtSearch.Text.Trim(),
        };

        DataSet ds = new DataSet();

        if (!branchObj.SearchBranches(ref ds))
        {
            toastrError(branchObj.ErrMessage);
            pnlEmpty.Visible = true;
            gvBranches.DataSource = null;
            gvBranches.DataBind();
            return;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            pnlEmpty.Visible = true;
            gvBranches.DataSource = null;
            gvBranches.DataBind();
            return;
        }

        pnlEmpty.Visible = false;
        gvBranches.DataSource = ds.Tables[0];
        gvBranches.DataBind();
    }

    protected void btnSearch_Click(object sender, EventArgs e)
    {
        gvBranches.PageIndex = 0;
        BindGrid();
    }

    protected void btnRefresh_Click(object sender, EventArgs e)
    {
        txtSearch.Text = "";
        gvBranches.PageIndex = 0;
        BindGrid();
    }

    protected void btnAddBranch_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/CompanyBranchesManage.aspx");
    }

    protected void gvBranches_PageIndexChanging(object sender, GridViewPageEventArgs e)
    {
        gvBranches.PageIndex = e.NewPageIndex;
        BindGrid();
    }

    protected void gvBranches_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string BranchId = e.CommandArgument.ToString();

        switch (e.CommandName)
        {
            case "EditBranch":
                Response.Redirect("~/Admin/CompanyBranchesManage.aspx?id=" + Server.UrlEncode(BranchId));
                break;

            case "DeleteBranch":
                DeleteBranch(BranchId);
                break;
        }
    }

    private void DeleteBranch(string branchId)
    {
        var branchObj = new clsCompanyBranches
        {
            BranchID = branchId,
            LastUpdateBy = CurrentUserId
        };

        if (branchObj.Delete())
        {
            toastrSuccess("Branch deleted successfully.");
            BindGrid();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(branchObj.ErrMessage) ? "Failed to delete branch." : branchObj.ErrMessage);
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
