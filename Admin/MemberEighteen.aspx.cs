
using System;
using System.Data;

// Card-grid view of the "Over 18 Children" report - children aged 18+ who
// don't yet have their own member record (MemberIDAlot IS NULL upstream, in
// sp_tb_member_child_det_sel_rpt). Ported from the old VB.NET
// clsmembers.LoadMembersChild()/gvOver18Child grid; a copy of MemberList.aspx's
// layout, adapted to the columns this report actually returns (no
// photo/QR/CNIC - children don't have those until they're converted into a
// member record).
public partial class MemberEighteen : System.Web.UI.Page
{
    // Must match the pageSize used by the client-side pager script in MemberEighteen.aspx.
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
        var memberObj = new clsmembers
        {
            CompanyID = CurrentCompanyId,
            Age = "18",
            Gender = "0",
            ChildNotMember = "True",
            ExcludeDOJ = "True"
        };

        DataSet ds = new DataSet();

        if (!memberObj.LoadMembersChild(ref ds))
        {
            toastrError(memberObj.ErrMessage);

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

        rptMembers.DataSource = ds.Tables[0];
        rptMembers.DataBind();
    }

    protected bool HasValue(object value)
    {
        return value != null && value != DBNull.Value && !string.IsNullOrWhiteSpace(value.ToString());
    }

    protected string FormatDob(object dob)
    {
        return DateTime.TryParse(dob?.ToString(), out DateTime dt)
            ? dt.ToString("dd-MMM-yyyy")
            : "&mdash;";
    }

    private void toastrError(string message)
    {
        string script = $"toastr.error('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        System.Web.UI.ScriptManager.RegisterStartupScript(this, GetType(), "toastrError_" + Guid.NewGuid(), script, true);
    }
}
