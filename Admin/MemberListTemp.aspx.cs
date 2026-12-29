
using System;
using System.Data;
using System.Web.UI.WebControls;

// Card-grid view of tb_member_mst_temp rows with IsUpdatedFlag = 1 - i.e. the
// same "pending profile update request" data as the Dashboard's
// "Update Information Requests" grid, but as a full searchable/paged list
// (a copy of MemberList.aspx's layout, bound to clsMemberUpdateRequest
// instead of the live clsmembers table).
public partial class MemberListTemp : System.Web.UI.Page
{
    // Must match the pageSize used by the client-side pager script in MemberListTemp.aspx.
    protected const int PageSize = 24;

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
        var reqObj = new clsMemberUpdateRequest { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (!reqObj.LoadUpdateRequests(ref ds))
        {
            toastrError(reqObj.ErrMessage);

            pnlEmpty.Visible = true;

            rptMembers.DataSource = null;
            rptMembers.DataBind();

            return;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            pnlEmpty.Visible = true;

            rptMembers.DataSource = null;
            rptMembers.DataBind();

            return;
        }

        pnlEmpty.Visible = false;

        AddFamilyNames(ds.Tables[0]);

        rptMembers.DataSource = ds.Tables[0];
        rptMembers.DataBind();
    }

    // tb_member_mst_temp only carries FamilyID, not the family's display
    // name - resolve it the same way every other family dropdown in the app
    // does (clsmembers.SearchFamilyName with no FamilyID = every family for
    // the company), then merge it into a MemberFamilyName column.
    private void AddFamilyNames(DataTable members)
    {
        members.Columns.Add("MemberFamilyName", typeof(string));

        var familyObj = new clsmembers { CompanyID = Session["CompanyId"]?.ToString() };
        DataSet familyDs = new DataSet();

        if (!familyObj.SearchFamilyName(ref familyDs) || familyDs.Tables.Count == 0)
            return;

        var familyNames = new System.Collections.Generic.Dictionary<string, string>();
        foreach (DataRow familyRow in familyDs.Tables[0].Rows)
        {
            string familyId = familyRow["FamilyID"]?.ToString();
            if (!string.IsNullOrEmpty(familyId) && !familyNames.ContainsKey(familyId))
                familyNames[familyId] = familyRow["FamilyName"]?.ToString();
        }

        foreach (DataRow member in members.Rows)
        {
            string familyId = member["FamilyID"]?.ToString();
            member["MemberFamilyName"] = (!string.IsNullOrEmpty(familyId) && familyNames.TryGetValue(familyId, out var name))
                ? name
                : "";
        }
    }

    // tb_member_mst_temp's PicPath is stored relative to the Admin folder
    // (matches the "~/Admin/" + PicPath convention already used for this
    // same data on Dashboard.aspx's Update Information Requests grid).
    protected string GetAvatarUrl(object picPath)
    {
        var path = picPath as string;
        return ResolveUrl(string.IsNullOrEmpty(path) ? "~/Images/avatar.jpg" : "~/Admin/" + path);
    }

    protected string GetMemberQrUrl(object cnic)
    {
        var value = cnic as string;
        if (string.IsNullOrEmpty(value)) return "";
        return ResolveUrl("~/Admin/MemberQrCode.ashx?v=2&cnic=" + Server.UrlEncode(value));
    }

    protected bool HasValue(object value)
    {
        return value != null && value != DBNull.Value && !string.IsNullOrWhiteSpace(value.ToString());
    }

    protected void rptMembers_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        if (e.CommandName == "PreviewInfoReq")
        {
            string memberId = e.CommandArgument.ToString();
            Response.Redirect("~/Admin/MemberUploadInformation.aspx?memberId=" + Server.UrlEncode(memberId));
        }
    }

    private void toastrError(string message)
    {
        string script = $"toastr.error('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        System.Web.UI.ScriptManager.RegisterStartupScript(this, GetType(), "toastrError_" + Guid.NewGuid(), script, true);
    }
}
