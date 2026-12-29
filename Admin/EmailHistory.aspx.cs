using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.UI;
using System.Web.UI.WebControls;

// Email History (Setup -> Member -> Email History): every email the website sent to members, filterable by date, tag (kind of email),
// the user who caused it, status and text; the email can be shown as it was sent; Excel. Page -> clsEmailHistory -> tb_email_history_* procedures.
public partial class Admin_EmailHistory : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private bool IsMember => !string.IsNullOrEmpty(Session["MemberId"]?.ToString()) && Session["MemberId"].ToString() != "0";

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsMember)
        {
            Response.Redirect("Dashboard.aspx");
            return;
        }

        if (!IsPostBack)
        {
            txtFrom.Text = DateTime.Today.AddDays(-30).ToString("dd-MM-yyyy");
            txtTo.Text = DateTime.Today.ToString("dd-MM-yyyy");
            BindLists("", "");
            BindAll();
        }
    }

    protected void Page_PreRender(object sender, EventArgs e)
    {
        if (gvEmails.Rows.Count > 0) gvEmails.HeaderRow.TableSection = TableRowSection.TableHeader;
    }

    private static DateTime? ParseDate(string s)
    {
        DateTime d;
        return DateTime.TryParseExact((s ?? "").Trim(), "dd-MM-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : (DateTime?)null;
    }

    private clsEmailHistory Filter()
    {
        return new clsEmailHistory
        {
            CompanyId = CurrentCompanyId,
            DateFrom = ParseDate(txtFrom.Text),
            DateTo = ParseDate(txtTo.Text),
            Tag = ddlTag.SelectedValue,
            Status = ddlStatus.SelectedValue,
            User = ddlUser.SelectedValue,
            Search = txtSearch.Text
        };
    }

    // tag and user dropdowns (with the counts of the period) and the tag chips
    private void BindLists(string selTag, string selUser)
    {
        var obj = Filter();
        obj.Tag = ""; obj.User = ""; obj.Status = ""; obj.Search = "";
        var ds = new DataSet();

        ddlTag.Items.Clear(); ddlTag.Items.Add(new ListItem("All tags", ""));
        ddlUser.Items.Clear(); ddlUser.Items.Add(new ListItem("All users", ""));

        if (obj.LoadLists(ref ds) && ds.Tables.Count > 1)
        {
            foreach (DataRow r in ds.Tables[0].Rows)
                ddlTag.Items.Add(new ListItem(Convert.ToString(r["Tag"]) + "  (" + r["Emails"] + ")", Convert.ToString(r["Tag"])));
            foreach (DataRow r in ds.Tables[1].Rows)
                ddlUser.Items.Add(new ListItem(Convert.ToString(r["UserName"]) + "  (" + r["Emails"] + ")", Convert.ToString(r["UserName"])));

            rptTags.DataSource = ds.Tables[0];
            rptTags.DataBind();
        }
        else if (!string.IsNullOrEmpty(obj.ErrMessage))
        {
            Message("danger", obj.ErrMessage);
        }

        if (ddlTag.Items.FindByValue(selTag) != null) ddlTag.SelectedValue = selTag;
        if (ddlUser.Items.FindByValue(selUser) != null) ddlUser.SelectedValue = selUser;
    }

    private DataTable Load()
    {
        var obj = Filter();
        var ds = new DataSet();
        if (!obj.Load(ref ds) || ds.Tables.Count == 0)
        {
            Message("danger", string.IsNullOrEmpty(obj.ErrMessage) ? "Could not load the email history." : obj.ErrMessage);
            return null;
        }
        return ds.Tables[0];
    }

    private void BindAll()
    {
        DataTable dt = Load();
        gvEmails.DataSource = dt;
        gvEmails.DataBind();

        int failed = 0;
        if (dt != null) foreach (DataRow r in dt.Rows) if (Convert.ToString(r["Status"]) == "Failed") failed++;
        litCount.Text = dt == null ? "" : dt.Rows.Count + " email(s)" + (dt.Rows.Count >= 500 ? " (the newest 500 - narrow the dates or filters to see older ones)" : "") +
                        (failed > 0 ? " &middot; <span class='text-danger fw-semibold'>" + failed + " failed</span>" : "");
    }

    private void Message(string kind, string text)
    {
        litMsg.Text = "<div class=\"alert alert-" + kind + " py-2\">" + HttpUtility.HtmlEncode(text) + "</div>";
    }

    protected void btnSearch_Click(object sender, EventArgs e)
    {
        BindLists(ddlTag.SelectedValue, ddlUser.SelectedValue);
        BindAll();
    }

    protected void btnClear_Click(object sender, EventArgs e)
    {
        txtFrom.Text = DateTime.Today.AddDays(-30).ToString("dd-MM-yyyy");
        txtTo.Text = DateTime.Today.ToString("dd-MM-yyyy");
        txtSearch.Text = "";
        ddlStatus.SelectedValue = "";
        BindLists("", "");
        BindAll();
    }

    protected void rptTags_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        string tag = Convert.ToString(e.CommandArgument);
        // clicking the chip of the tag that is already chosen shows all tags again
        string sel = ddlTag.SelectedValue == tag ? "" : tag;
        BindLists(sel, ddlUser.SelectedValue);
        BindAll();
    }

    private static string Tag(string css, string text)
    {
        return "<span class=\"" + css + "\">" + HttpUtility.HtmlEncode(text) + "</span>";
    }

    protected void gvEmails_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;
        var drv = (DataRowView)e.Row.DataItem;

        ((Literal)e.Row.FindControl("litTag")).Text = Tag("eh-tag", Convert.ToString(drv["Tag"]));

        string subject = Convert.ToString(drv["Subject"]);
        ((Literal)e.Row.FindControl("litSubject")).Text = "<div class=\"eh-sub\" title=\"" + HttpUtility.HtmlAttributeEncode(subject) + "\">" + HttpUtility.HtmlEncode(subject) + "</div>";

        string name = Convert.ToString(drv["MemberName"]), no = Convert.ToString(drv["MemberShipNo"]);
        ((Literal)e.Row.FindControl("litMember")).Text = string.IsNullOrEmpty(name) ? "<span class=\"text-muted\">-</span>"
            : "<a href=\"" + ResolveUrl("~/Admin/MemberFeeReceipt.aspx?id=" + drv["MemberId"]) + "\">" + HttpUtility.HtmlEncode(name) + "</a><div class=\"small text-muted\">" + HttpUtility.HtmlEncode(no) + "</div>";

        string st = Convert.ToString(drv["Status"]), err = Convert.ToString(drv["ErrorMessage"]);
        ((Literal)e.Row.FindControl("litStatus")).Text = "<span class=\"eh-st " + (st == "Sent" ? "eh-ok" : st == "Failed" ? "eh-bad" : "eh-test") + "\" title=\"" +
            HttpUtility.HtmlAttributeEncode(err) + "\">" + HttpUtility.HtmlEncode(st) + "</span>" +
            (err.Length > 0 ? "<div class=\"small text-muted\" style=\"max-width:320px;white-space:normal\">" +
                HttpUtility.HtmlEncode(err.Length > 160 ? err.Substring(0, 160) + "..." : err) + "</div>" : "");
    }

    protected void gvEmails_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName != "ViewBody") return;

        int id;
        if (!int.TryParse(Convert.ToString(e.CommandArgument), out id)) return;

        var obj = new clsEmailHistory { CompanyId = CurrentCompanyId };
        var ds = new DataSet();
        if (!obj.LoadBody(id, ref ds) || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            Message("danger", "The email could not be loaded.");
            return;
        }

        DataRow r = ds.Tables[0].Rows[0];
        var data = new Dictionary<string, object>
        {
            { "title", Convert.ToString(r["Subject"]) },
            { "meta", Convert.ToDateTime(r["SentOn"]).ToString("dd-MMM-yyyy HH:mm", CultureInfo.InvariantCulture) + "  |  " + Convert.ToString(r["Tag"]) +
                      "  |  To: " + Convert.ToString(r["ToAddress"]) + "  |  " + Convert.ToString(r["Status"]) },
            { "error", Convert.ToString(r["ErrorMessage"]) },
            { "html", Convert.ToString(r["BodyHtml"]) }
        };

        string json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(data).Replace("</", "<\\/");
        ScriptManager.RegisterStartupScript(this, GetType(), "ehShow_" + Guid.NewGuid().ToString("N"), "ehShowBody(" + json + ");", true);
    }

    protected void btnExcel_Click(object sender, EventArgs e)
    {
        DataTable dt = Load();
        if (dt == null) return;

        var ex = new DataTable();
        foreach (string c in new[] { "Sent On", "Tag", "To", "Subject", "Member", "Membership No", "Sent By", "Status", "Error" }) ex.Columns.Add(c);
        foreach (DataRow r in dt.Rows)
            ex.Rows.Add(Convert.ToDateTime(r["SentOn"]).ToString("dd-MMM-yyyy HH:mm", CultureInfo.InvariantCulture), r["Tag"], r["ToAddress"], r["Subject"],
                        r["MemberName"], r["MemberShipNo"], r["SentByUser"], r["Status"], r["ErrorMessage"]);

        var titles = new List<string>
        {
            "Email History",
            "From " + txtFrom.Text + " to " + txtTo.Text +
                (string.IsNullOrEmpty(ddlTag.SelectedValue) ? "" : " | Tag: " + ddlTag.SelectedValue) +
                (string.IsNullOrEmpty(ddlUser.SelectedValue) ? "" : " | User: " + ddlUser.SelectedValue) +
                (string.IsNullOrEmpty(ddlStatus.SelectedValue) ? "" : " | Status: " + ddlStatus.SelectedValue)
        };
        clsExcelExport.StreamDataTable(Context, ex, "EmailHistory", titles, null, true);
    }
}
