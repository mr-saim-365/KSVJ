using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class UserRoleList : System.Web.UI.Page
{
    // NOTE: adjust these Session key names to match your actual login flow.
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string CurrentUserId => Session["UserId"]?.ToString();

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindGrid();
        }
    }

    protected void btnBack_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/Dashboard.aspx");
    }


    private void BindGrid()
    {
        var roleObj = new clsRoleType
        {
            RoleId = "",
            RoleIDCompanyWise = "",
            CompanyID = CurrentCompanyId
        };

        DataSet ds = new DataSet();

        if (!roleObj.LoadAllRecords(ref ds))
        {
            toastrError(roleObj.ErrMessage);
            pnlEmpty.Visible = true;
            gvRoles.DataSource = null;
            gvRoles.DataBind();
            return;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            pnlEmpty.Visible = true;
            gvRoles.DataSource = null;
            gvRoles.DataBind();
            return;
        }

        DataView view = ds.Tables[0].DefaultView;

        string searchText = txtSearch.Text.Trim();
        if (!string.IsNullOrEmpty(searchText))
        {
            // Escape single quotes for the DataView filter expression syntax (doubled, same as SQL)
            string escaped = searchText.Replace("'", "''");
            view.RowFilter = $"RoleName LIKE '%{escaped}%'";
        }
        else
        {
            view.RowFilter = "";
        }

        if (view.Count == 0)
        {
            pnlEmpty.Visible = true;
            gvRoles.DataSource = null;
            gvRoles.DataBind();
            return;
        }

        pnlEmpty.Visible = false;
        gvRoles.DataSource = view;
        gvRoles.DataBind();

        gvRoles.HeaderRow.TableSection = TableRowSection.TableHeader;
    }

    protected void btnSearch_Click(object sender, EventArgs e)
    {
        BindGrid();
    }

    protected void btnRefresh_Click(object sender, EventArgs e)
    {
        txtSearch.Text = "";
        BindGrid();
    }

    protected void btnAddRole_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/UserRoleManage.aspx");
    }

    protected void gvRoles_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string roleId = e.CommandArgument.ToString();

        switch (e.CommandName)
        {
            case "EditRole":
                Response.Redirect("~/Admin/UserRoleManage.aspx?id=" + Server.UrlEncode(roleId));
                break;

            case "ManagePermissions":
                // Placeholder - the RoleAccessMaster permission screen is a separate build.
                Response.Redirect("~/Admin/UserRoleAccessManage.aspx?id=" + Server.UrlEncode(roleId));
                break;

            case "DeleteRole":
                DeleteRole(roleId);
                break;
        }
    }

    private void DeleteRole(string roleId)
    {
        var roleObj = new clsRoleType
        {
            RoleId = roleId,
            DeletedBy = CurrentUserId
        };

        if (roleObj.Delete())
        {
            toastrSuccess("Role deleted successfully.");
            BindGrid();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(roleObj.ErrMessage) ? "Failed to delete role." : roleObj.ErrMessage);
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
