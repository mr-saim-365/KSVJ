using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class CompanyList : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindGrid();
        }
    }

    private void BindGrid()
    {
        var companyObj = new clsCompany
        {
            SearchText = txtSearch.Text.Trim(),
            // Preserving the original page's own filtering behavior exactly:
            // scoped to the session's CompanyID when set, or all companies
            // when it's blank (e.g. a super-admin session).
            CompanyID = CurrentCompanyId
        };

        DataSet ds = new DataSet();

        if (!companyObj.SearchCompany(ref ds))
        {
            toastrError(companyObj.ErrMessage);
            pnlEmpty.Visible = true;
            gvCompany.DataSource = null;
            gvCompany.DataBind();
            return;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            pnlEmpty.Visible = true;
            gvCompany.DataSource = null;
            gvCompany.DataBind();
            return;
        }

        pnlEmpty.Visible = false;
        gvCompany.DataSource = ds.Tables[0];
        gvCompany.DataBind();
    }

    protected void btnSearch_Click(object sender, EventArgs e)
    {
        gvCompany.PageIndex = 0;
        BindGrid();
    }

    protected void btnRefresh_Click(object sender, EventArgs e)
    {
        txtSearch.Text = "";
        gvCompany.PageIndex = 0;
        BindGrid();
    }

    protected void btnAddCompany_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/CompanyManage.aspx");
    }

    protected void gvCompany_PageIndexChanging(object sender, GridViewPageEventArgs e)
    {
        gvCompany.PageIndex = e.NewPageIndex;
        BindGrid();
    }

    protected void gvCompany_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string companyId = e.CommandArgument.ToString();

        switch (e.CommandName)
        {
            case "EditCompany":
                // FIX: the original always redirected to editing Session("CompanyID")
                // regardless of which row was clicked - now passes the actual row's ID.
                Response.Redirect("~/Admin/CompanyManage.aspx?id=" + Server.UrlEncode(companyId));
                break;

            case "DeleteCompany":
                DeleteCompany(companyId);
                break;
        }
    }

    private void DeleteCompany(string companyId)
    {
        var companyObj = new clsCompany { CompanyID = companyId };

        if (companyObj.Delete())
        {
            toastrSuccess("Company deleted successfully.");
            BindGrid();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(companyObj.ErrMessage) ? "Failed to delete company." : companyObj.ErrMessage);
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
