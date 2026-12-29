using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class UserList : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string CurrentUserId => Session["UserId"]?.ToString();
    private string CurrentRoleId => Session["RoleId"]?.ToString();

    private bool IsAdmin => CurrentRoleId == "1";
    private bool IsMemberRole => CurrentRoleId == "15";

    // The validated ?type= value for this request. Set once in Page_Load and
    // reused for every postback via ViewState so search can't accidentally
    // flip the view.
    private string CurrentType
    {
        get => ViewState["Type"] as string;
        set => ViewState["Type"] = value;
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            string type = (Request.QueryString["type"] ?? "").Trim().ToLower();

            // Whitelist only - anything else (typo, blank, tampered value) is
            // treated the same as an invalid request, never passed through to
            // the SP as-is.
            if (type != "staff" && type != "member")
            {
                Response.Redirect("~/Admin/UserList.aspx?type=staff", endResponse: true);
                return;
            }

            CurrentType = type;

            BindGrid();
        }
    }

    /// <summary>
    /// DataTables paginates/sorts entirely client-side, so this now requests
    /// the FULL matching result set in one call (matching the same "get
    /// everything" approach already used elsewhere in this app for lists in
    /// the hundreds-of-rows range, e.g. Country). This also lets stats be
    /// computed from the SAME dataset instead of a second, separate query -
    /// the old code called SearchUsers twice per page load (once paged, once
    /// unpaged just for the stat cards); now it's called once.
    /// </summary>
    private void BindGrid()
    {
        var usersObj = new cls_Users
        {
            Type = CurrentType,
            SearchText = txtSearch.Text.Trim(),
            CompanyId = CurrentCompanyId,
            UserId = CurrentUserId,
            RoleId = CurrentRoleId,
            PageNumber = "1",
            PageSize = "100000",
            SortColumn = "FullName",
            SortDirection = "ASC"
        };

        DataSet ds = new DataSet();
        bool ok = usersObj.SearchUsers(ref ds);

        // The stored procedure is the source of truth for authorization, not
        // just the data filter. This is what backs requirement 6 - manually
        // editing the URL to ?type=member does not get past this, because the
        // check runs server-side against RoleId/CompanyId from Session, not
        // from anything the client controls.
        if (!usersObj.IsAuthorized)
        {
            pnlAccessDenied.Visible = true;
            pnlContent.Visible = false;
            return;
        }

        pnlAccessDenied.Visible = false;
        pnlContent.Visible = true;

        if (!ok)
        {
            toastrError(usersObj.ErrMessage);
            pnlEmpty.Visible = true;
            gvUsers.DataSource = null;
            gvUsers.DataBind();
            SetStatCards(0, 0, 0, 0);
            return;
        }

        // Tables[0] is the meta row (IsAuthorized/TotalRecords, already consumed
        // inside SearchUsers). Tables[1] is the actual data.
        if (ds.Tables.Count < 2 || ds.Tables[1].Rows.Count == 0)
        {
            pnlEmpty.Visible = true;
            gvUsers.DataSource = null;
            gvUsers.DataBind();
            SetStatCards(0, 0, 0, 0);
            return;
        }

        pnlEmpty.Visible = false;

        DataTable dt = ds.Tables[1];
        gvUsers.DataSource = dt;
        gvUsers.DataBind();

        // DataTables requires an explicit <thead>/<tbody> structure - GridView
        // doesn't render one by default. Setting this on the header row is
        // enough; ASP.NET's renderer then wraps the remaining rows in <tbody>
        // automatically.

        gvUsers.HeaderRow.TableSection = TableRowSection.TableHeader;

        ComputeStatCardsFrom(dt);
    }

    private void ComputeStatCardsFrom(DataTable dt)
    {
        int total = dt.Rows.Count;
        int active = 0, inactive = 0, newThisMonth = 0;

        foreach (DataRow row in dt.Rows)
        {
            string status = row["Status"]?.ToString();
            if (status == "Active") active++;
            else inactive++;

            if (row.Table.Columns.Contains("CreatedOn") && row["CreatedOn"] != DBNull.Value)
            {
                if (DateTime.TryParse(row["CreatedOn"].ToString(), out DateTime createdOn))
                {
                    if (createdOn.Month == DateTime.Now.Month && createdOn.Year == DateTime.Now.Year)
                        newThisMonth++;
                }
            }
        }

        SetStatCards(total, active, inactive, newThisMonth);
    }

    private void SetStatCards(int total, int active, int inactive, int newThisMonth)
    {
        litTotalUsers.Text = total.ToString();
        litActiveUsers.Text = active.ToString();
        litInactiveUsers.Text = inactive.ToString();
        litNewThisMonth.Text = newThisMonth.ToString();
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

    protected void btnAddUser_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/UserManage.aspx");
    }

    protected void gvUsers_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType == DataControlRowType.DataRow)
        {
            var btnResetPwd = (LinkButton)e.Row.FindControl("btnResetPwd");
            if (btnResetPwd != null)
            {
                btnResetPwd.Visible = IsAdmin;
            }
        }
    }

    protected void gvUsers_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string userId = e.CommandArgument.ToString();

        switch (e.CommandName)
        {
            case "EditUser":
                Response.Redirect("~/Admin/UserManage.aspx?id=" + Server.UrlEncode(userId));
                break;

            case "ResetPassword":
                Response.Redirect("~/Admin/UserResetPassword.aspx?id=" + Server.UrlEncode(userId));
                break;

            case "DeleteUser":
                DeleteUser(userId);
                break;
        }
    }

    private void DeleteUser(string userId)
    {
        var usersObj = new cls_Users
        {
            UserId = userId,
            DeletedBy = CurrentUserId
        };

        if (usersObj.Delete())
        {
            toastrSuccess("User deleted successfully.");
            BindGrid();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(usersObj.ErrMessage) ? "Failed to delete user." : usersObj.ErrMessage);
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
