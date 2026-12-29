using System;
using System.Data;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

// Member Donation History: pick any member (searchable list) and open that member's donation history page (MemberFeeReceipt.aspx).
// Staff only; a member login goes straight to their own history.
public partial class Admin_MemberDonationHistory : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string CurrentMemberId => Session["MemberId"]?.ToString();
    private bool IsMember => !string.IsNullOrEmpty(CurrentMemberId) && CurrentMemberId != "0";

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsMember)
        {
            Response.Redirect("~/Admin/MemberFeeReceipt.aspx?id=" + Server.UrlEncode(CurrentMemberId));
            return;
        }

        if (!IsPostBack)
            LoadMembers();
    }

    private void LoadMembers()
    {
        var obj = new clsmembers { SearchText = "", CompanyID = CurrentCompanyId, MemberID = "0" };
        var ds = new DataSet();

        ddlMembers.Items.Clear();
        ddlMembers.Items.Add(new ListItem("-- select member --", ""));

        if (!obj.SearchRecordsMemberMst(ref ds) || ds.Tables.Count == 0)
        {
            litMsg.Text = "<div class=\"alert alert-danger py-2\">" +
                          HttpUtility.HtmlEncode(string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to load members." : obj.ErrMessage) + "</div>";
            return;
        }

        foreach (DataRow r in ds.Tables[0].Rows)
        {
            ddlMembers.Items.Add(new ListItem(
                Convert.ToString(r["MemberName"]) + "  |  " +
                Convert.ToString(r["MemberShipNo"]) + "  |  " +
                Convert.ToString(r["CNICNo"]),
                Convert.ToString(r["MemberID"])));
        }
    }

    protected void ddlMembers_SelectedIndexChanged(object sender, EventArgs e)
    {
        int id;
        if (int.TryParse(ddlMembers.SelectedValue, out id) && id > 0)
            Response.Redirect("~/Admin/MemberFeeReceipt.aspx?id=" + id);
    }
}
