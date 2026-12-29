using System;
using System.Data;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

// Member ID card (front + back): view, print, download as PDF.
//  - Member login : always the member's own card.
//  - Staff / admin: search and pick any member.
public partial class Admin_MemberIdCard : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string CurrentMemberId => Session["MemberId"]?.ToString();
    private bool IsMember => !string.IsNullOrEmpty(CurrentMemberId) && CurrentMemberId != "0";

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsPostBack)
            return;

        // Dropdown: all members for admin / staff; only their own (locked) for a member login
        LoadMembers();

        if (IsMember)
        {
            ShowCard(CurrentMemberId);
            return;
        }

        // Staff: ?id= opens a member directly (e.g. a link from the member list)
        string id = Request.QueryString["id"];

        int n;
        if (!string.IsNullOrEmpty(id) && int.TryParse(id, out n) && n > 0 &&
            ddlMembers.Items.FindByValue(n.ToString()) != null)
        {
            ddlMembers.SelectedValue = n.ToString();
            ShowCard(n.ToString());
        }
        else
        {
            pnlEmpty.Visible = true;
        }
    }

    // The member whose card is shown: own card for a member login (never taken from
    // the page), the picked one for staff
    private string SelectedMemberId()
    {
        if (IsMember)
            return CurrentMemberId;

        int n;
        string v = ViewState["IdCardMemberId"] as string;

        return (!string.IsNullOrEmpty(v) && int.TryParse(v, out n) && n > 0) ? n.ToString() : null;
    }

    private void LoadMembers()
    {
        // A member login only gets their own row from the search (same rule as Member List)
        var obj = new clsmembers
        {
            SearchText = "",
            CompanyID = CurrentCompanyId,
            MemberID = IsMember ? CurrentMemberId : "0"
        };

        DataSet ds = new DataSet();

        ddlMembers.Items.Clear();

        if (!IsMember)
            ddlMembers.Items.Add(new ListItem("-- select member --", ""));

        if (!obj.SearchRecordsMemberMst(ref ds) || ds.Tables.Count == 0)
        {
            toastrError(string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to load members." : obj.ErrMessage);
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

        if (IsMember)
        {
            // Locked to their own name
            ddlMembers.SelectedValue = CurrentMemberId;
            ddlMembers.Enabled = false;
        }
    }

    protected void ddlMembers_SelectedIndexChanged(object sender, EventArgs e)
    {
        if (IsMember)
        {
            ShowCard(CurrentMemberId);
            return;
        }

        if (string.IsNullOrEmpty(ddlMembers.SelectedValue))
        {
            pnlCard.Visible = false;
            pnlEmpty.Visible = true;
            return;
        }

        ShowCard(ddlMembers.SelectedValue);
    }

    private void ShowCard(string memberId)
    {
        string err;
        MemberIdCardData d = MemberIdCardHelper.Load(Server, memberId, CurrentCompanyId, out err);

        if (d == null)
        {
            pnlCard.Visible = false;
            pnlEmpty.Visible = true;
            toastrError(err);
            return;
        }

        ViewState["IdCardMemberId"] = memberId;


        litCard.Text = "<style>" + MemberIdCardHelper.Css() + "</style>" + MemberIdCardHelper.CardsHtml(d);

        pnlCard.Visible = true;
        pnlEmpty.Visible = false;
    }

    protected void btnDownloadPdf_Click(object sender, EventArgs e)
    {
        string memberId = SelectedMemberId();

        if (memberId == null)
        {
            toastrError("Please select a member first.");
            return;
        }

        string err;
        MemberIdCardData d = MemberIdCardHelper.Load(Server, memberId, CurrentCompanyId, out err);

        if (d == null)
        {
            toastrError(err);
            return;
        }

        byte[] pdf;

        try
        {
            pdf = MemberIdCardHelper.Pdf(d);
        }
        catch (Exception ex)
        {
            toastrError("Unable to create the PDF. " + ex.Message);
            return;
        }

        string name = "MemberIdCard-" + (string.IsNullOrWhiteSpace(d.MembershipNo) ? memberId : d.MembershipNo) + ".pdf";

        Response.Clear();
        Response.ContentType = "application/pdf";
        Response.AddHeader("Content-Disposition",
            "attachment; filename=\"" + HttpUtility.UrlPathEncode(name.Replace("\"", "")) + "\"");
        Response.BinaryWrite(pdf);
        Response.End();
    }

    private void toastrError(string message)
    {
        string script = "toastr.error('" + HttpUtility.JavaScriptStringEncode(message) + "');";
        ScriptManager.RegisterStartupScript(this, GetType(), "toastrError_" + Guid.NewGuid(), script, true);
    }
}
