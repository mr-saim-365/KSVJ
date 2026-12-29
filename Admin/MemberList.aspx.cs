
using System;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class MemberList : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();

    // The member id of the currently logged-in user, if their login is tied
    // to a specific member record (set in Login.aspx.cs). A plain staff user
    // will have this empty/"0" and should see every member row.
    private string CurrentMemberId => Session["MemberId"]?.ToString();
    private bool IsMember => !string.IsNullOrEmpty(CurrentMemberId) && CurrentMemberId != "0";

    // Paging is done in the database (sp_tb_member_mst_search_paged, SQL/member_list_paging.sql):
    // only the cards of one page are read and sent to the browser.
    private const int PageSize = 24;        // 2, 3, 4 or 6 cards per row all give full rows

    private int CurrentPage
    {
        get { return ViewState["ML_Page"] is int p && p > 0 ? p : 1; }
        set { ViewState["ML_Page"] = value; }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            // coming back from a member: the same search and page as before
            var savedSearch = Session["ML_Search"] as string;

            if (!string.IsNullOrEmpty(savedSearch) && !IsMember)
                txtSearch.Text = savedSearch;

            if (!IsMember && Session["ML_Page"] is int savedPage && savedPage > 0)
                CurrentPage = savedPage;

            BindGrid();
        }
    }

    protected void txtSearch_TextChanged(object sender, EventArgs e)
    {
        CurrentPage = 1;
        BindGrid();
    }

    protected void rptPager_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        int page;
        if (!int.TryParse(Convert.ToString(e.CommandArgument), out page) || page < 1)
            return;

        CurrentPage = page;
        BindGrid();

        System.Web.UI.ScriptManager.RegisterStartupScript(
            this, GetType(), "mlTop_" + Guid.NewGuid(), "window.scrollTo(0, 0);", true);
    }

    private void BindGrid()
    {
        var memberObj = new clsmembers
        {
            SearchText = txtSearch.Text.Trim(),
            CompanyID = CurrentCompanyId,

            // A logged-in member only sees their own row.
            // Staff/admin passes "0" = no MemberID restriction.
            MemberID = IsMember ? CurrentMemberId : "0"
        };

        DataSet ds = new DataSet();
        int page = CurrentPage;
        int totalRows;

        if (!memberObj.SearchRecordsMemberMstPaged(ref ds, ref page, PageSize, out totalRows))
        {
            toastrError(memberObj.ErrMessage);
            ShowNoMembers();
            return;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            ShowNoMembers();
            return;
        }

        CurrentPage = page;             // the page really returned (the last one when the page was too high)

        pnlEmpty.Visible = false;

        rptMembers.DataSource = ds.Tables[0];
        rptMembers.DataBind();

        BindPager(page, totalRows, ds.Tables[0].Rows.Count);

        Session["ML_Search"] = txtSearch.Text.Trim();
        Session["ML_Page"] = page;
    }

    private void ShowNoMembers()
    {
        pnlEmpty.Visible = true;
        pnlPager.Visible = false;

        rptMembers.DataSource = null;
        rptMembers.DataBind();
    }

    // « ‹ 1 … 4 5 [6] 7 8 … 40 › »  and  "Showing 121 to 144 of 950 members"
    private void BindPager(int page, int totalRows, int rowsOnPage)
    {
        int lastPage = (totalRows + PageSize - 1) / PageSize;
        int first = (page - 1) * PageSize + 1;

        litPageInfo.Text = string.Format("Showing {0:N0} to {1:N0} of {2:N0} members",
            first, first + rowsOnPage - 1, totalRows);

        pnlPager.Visible = true;
        rptPager.Visible = lastPage > 1;

        if (lastPage <= 1)
            return;

        var items = new DataTable();
        items.Columns.Add("Text", typeof(string));
        items.Columns.Add("Page", typeof(int));
        items.Columns.Add("Css", typeof(string));

        if (page > 1)
            items.Rows.Add("<i class=\"fa-solid fa-chevron-left\"></i>", page - 1, "");

        int from = Math.Max(1, page - 2);
        int to = Math.Min(lastPage, page + 2);

        if (from > 1)
        {
            items.Rows.Add("1", 1, "");
            if (from > 2) items.Rows.Add("&hellip;", Math.Max(1, page - 5), "");
        }

        for (int i = from; i <= to; i++)
            items.Rows.Add(i.ToString(), i, i == page ? "current" : "");

        if (to < lastPage)
        {
            if (to < lastPage - 1) items.Rows.Add("&hellip;", Math.Min(lastPage, page + 5), "");
            items.Rows.Add(lastPage.ToString("N0"), lastPage, "");
        }

        if (page < lastPage)
            items.Rows.Add("<i class=\"fa-solid fa-chevron-right\"></i>", page + 1, "");

        rptPager.DataSource = items;
        rptPager.DataBind();
    }

    protected void btnAddMember_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/MemberManage.aspx");
    }

    protected string GetAvatarUrl(object picPath)
    {
        var path = picPath as string;
        return ResolveUrl(string.IsNullOrEmpty(path) ? "~/Images/avatar.jpg" : path);
    }

    protected string GetMemberQrUrl(object cnic)
    {
        var value = cnic as string;
        if (string.IsNullOrEmpty(value)) return "";
        return ResolveUrl("~/Admin/MemberQrCode.ashx?v=2&cnic=" + Server.UrlEncode(value));
    }

    protected string GetStatusDotClass(object status)
    {
        return (status?.ToString() == "0") ? "status-active" : "status-inactive";
    }

    protected bool HasValue(object value)
    {
        return value != null && value != DBNull.Value && !string.IsNullOrWhiteSpace(value.ToString());
    }

    protected string GetDuesCss(object duesObj)
    {
        decimal dues = ToDecimal(duesObj);
        if (dues > 0) return "due";
        if (dues < 0) return "credit";
        return "clear";
    }

    protected string GetDuesText(object duesObj)
    {
        decimal dues = ToDecimal(duesObj);
        if (dues > 0) return string.Format("Rs {0:N0} Due", dues);
        if (dues < 0) return string.Format("Rs {0:N0} Credit", Math.Abs(dues));
        return "No Dues";
    }

    private static decimal ToDecimal(object value)
    {
        if (value == null || value == DBNull.Value) return 0;
        decimal.TryParse(value.ToString(), out var result);
        return result;
    }

    // the menu links "Member Manage" / "Donation History" are plain links: a member login sees them only on their own card
    protected bool CanOpenMember(object memberId)
    {
        return !IsMember || Convert.ToString(memberId) == CurrentMemberId;
    }

    protected void rptMembers_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        string memberId = e.CommandArgument.ToString();

        switch (e.CommandName)
        {
            case "MemberManage":
                if (IsMember && memberId != CurrentMemberId)
                {
                    toastrError("You do not have permission to edit this record.");
                    return;
                }

                Response.Redirect(
                    "~/Admin/MemberManage.aspx?id=" +
                    Server.UrlEncode(memberId) +
                    "&mode=edit"
                );
                break;


            case "MemberFeeReceipt":
                if (IsMember && memberId != CurrentMemberId)
                {
                    toastrError("You do not have permission to view this record.");
                    return;
                }

                Response.Redirect(
                    "~/Admin/MemberFeeReceipt.aspx?id=" +
                    Server.UrlEncode(memberId)
                );
                break;


            case "DeleteMember":
                if (IsMember && memberId != CurrentMemberId)
                {
                    toastrError("You do not have permission to delete this record.");
                    return;
                }

                DeleteMember(memberId);
                break;


            case "PurgeMember":
                // checked here as well: a hidden button is not protection
                if (!IsSuperUser || memberId == CurrentMemberId)
                {
                    toastrError("Only a super user can delete a member permanently.");
                    return;
                }

                PurgeMember(memberId);
                break;


            case "ViewDues":
                ShowFeeHistory(memberId);
                break;
        }
    }

    private void DeleteMember(string memberId)
    {
        var memberObj = new clsmembers
        {
            MemberID = memberId,
            CompanyID = CurrentCompanyId
        };

        if (memberObj.DeleteMemberMst())
        {
            toastrSuccess("Member deleted successfully.");
            BindGrid();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(memberObj.ErrMessage) ? "Failed to delete member." : memberObj.ErrMessage);
        }
    }

    // the permanent delete is for super users only (User "Is Super Admin")
    protected bool IsSuperUser
    {
        get
        {
            string flag = Convert.ToString(Session["IsAdmin"]);
            return flag == "1" || string.Equals(flag, "true", StringComparison.OrdinalIgnoreCase);
        }
    }

    protected string PurgeConfirm(object name, object shipNo)
    {
        string text = Convert.ToString(name) + " (#" + Convert.ToString(shipNo) + ") will be removed from the database "
            + "with family details, unpaid fee charges and document records. This CANNOT be undone.";

        return "return ShowConfirm(this,'Delete Permanently?','" + System.Web.HttpUtility.JavaScriptStringEncode(text)
            + "','warning','Delete permanently','#d33');";
    }

    private void PurgeMember(string memberId)
    {
        var purge = new clsMemberPurge { MemberID = memberId, CompanyID = CurrentCompanyId };

        if (purge.Purge())
        {
            toastrSuccess("Member permanently deleted.");
            BindGrid();
        }
        else
        {
            toastrError(purge.ErrMessage);
        }
    }

    // ---- deleted members (super user only): list, restore, delete permanently ----

    private bool ShowingDeleted
    {
        get { return ViewState["ML_Deleted"] as bool? == true; }
        set { ViewState["ML_Deleted"] = value; }
    }

    protected override void OnPreRender(EventArgs e)
    {
        base.OnPreRender(e);

        btnDeleted.Visible = IsSuperUser;

        bool deleted = ShowingDeleted && IsSuperUser;
        pnlDeleted.Visible = deleted;
        cardMembers.Visible = !deleted;
        btnDeleted.Text = deleted
            ? "<i class=\"fa-solid fa-users\"></i> Active Members"
            : "<i class=\"fa-solid fa-user-slash\"></i> Deleted";
    }

    protected void btnDeleted_Click(object sender, EventArgs e)
    {
        if (!IsSuperUser) return;

        ShowingDeleted = !ShowingDeleted;

        if (ShowingDeleted) BindDeleted();
        else BindGrid();
    }

    private void BindDeleted()
    {
        var obj = new clsMemberPurge { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (!obj.LoadDeleted(ref ds))
        {
            toastrError(obj.ErrMessage);
            return;
        }

        rptDeleted.DataSource = ds.Tables[0];
        rptDeleted.DataBind();

        litDeletedCount.Text = ds.Tables[0].Rows.Count == 0
            ? "No deleted members."
            : ds.Tables[0].Rows.Count.ToString("N0") + " deleted member(s)";
    }

    protected void rptDeleted_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        string memberId = Convert.ToString(e.CommandArgument);

        if (!IsSuperUser || memberId == CurrentMemberId)
        {
            toastrError("Only a super user can do this.");
            return;
        }

        var obj = new clsMemberPurge { MemberID = memberId, CompanyID = CurrentCompanyId };

        if (e.CommandName == "Restore")
        {
            if (obj.Restore()) toastrSuccess("Member restored.");
            else toastrError(obj.ErrMessage);
        }
        else if (e.CommandName == "Purge")
        {
            if (obj.Purge()) toastrSuccess("Member permanently deleted.");
            else toastrError(obj.ErrMessage);
        }

        BindDeleted();
    }

    private void ShowFeeHistory(string memberId)
    {
        var feeObj = new clsmemberFeeDetail
        {
            MemberID = memberId,
            CompanyID = CurrentCompanyId
        };

        DataSet ds = new DataSet();

        if (!feeObj.LoadFeeHistory(ref ds))
        {
            toastrError(feeObj.ErrMessage);
            return;
        }

        gvFeeDetail.DataSource = (ds.Tables.Count > 0) ? ds.Tables[0] : null;
        gvFeeDetail.DataBind();

        System.Web.UI.ScriptManager.RegisterStartupScript(
            this, GetType(), "showFeeHistory_" + Guid.NewGuid(), "showFeeHistoryModal();", true);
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