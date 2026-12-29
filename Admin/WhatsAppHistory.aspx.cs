using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

// WhatsApp History (Setup -> Member -> WhatsApp History): the messages sent through clsWhatsApp, filterable like the Email History,
// and a "Send a test message" box (plain text or an approved template). Page -> clsWhatsAppHistory -> tb_whatsapp_history_* procedures.
public partial class Admin_WhatsAppHistory : System.Web.UI.Page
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

        ShowSetup();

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
        if (gvWa.Rows.Count > 0) gvWa.HeaderRow.TableSection = TableRowSection.TableHeader;
    }

    private void ShowSetup()
    {
        if (clsWhatsApp.IsTestMode())
            litSetup.Text = "<div class=\"alert alert-warning py-2 small\"><b>Test mode is on</b> (<code>WA_TestMode</code>): messages are NOT sent to WhatsApp, they are only recorded here as \"Test mode\".</div>";
        else if (!clsWhatsApp.IsConfigured())
            litSetup.Text = "<div class=\"alert alert-warning py-2 small\"><b>WhatsApp is not set up yet.</b> Add <code>WA_AccessToken</code> (permanent System User token) and " +
                            "<code>WA_PhoneNumberId</code> to <code>Web.config</code> on the server. Optional: <code>WA_ApiVersion</code>, <code>WA_DefaultCountryCode</code>, <code>WA_TestMode</code>.</div>";
    }

    private static DateTime? ParseDate(string s)
    {
        DateTime d;
        return DateTime.TryParseExact((s ?? "").Trim(), "dd-MM-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : (DateTime?)null;
    }

    private clsWhatsAppHistory Filter()
    {
        return new clsWhatsAppHistory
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
                ddlTag.Items.Add(new ListItem(Convert.ToString(r["Tag"]) + "  (" + r["Messages"] + ")", Convert.ToString(r["Tag"])));
            foreach (DataRow r in ds.Tables[1].Rows)
                ddlUser.Items.Add(new ListItem(Convert.ToString(r["UserName"]) + "  (" + r["Messages"] + ")", Convert.ToString(r["UserName"])));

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
            Message("danger", string.IsNullOrEmpty(obj.ErrMessage) ? "Could not load the WhatsApp history." : obj.ErrMessage);
            return null;
        }
        return ds.Tables[0];
    }

    private void BindAll()
    {
        DataTable dt = Load();
        gvWa.DataSource = dt;
        gvWa.DataBind();

        int failed = 0;
        if (dt != null) foreach (DataRow r in dt.Rows) if (Convert.ToString(r["Status"]) == "Failed") failed++;
        litCount.Text = dt == null ? "" : dt.Rows.Count + " message(s)" + (dt.Rows.Count >= 500 ? " (the newest 500 - narrow the dates or filters to see older ones)" : "") +
                        (failed > 0 ? " &middot; <span class='text-danger fw-semibold'>" + failed + " failed</span>" : "");
    }

    private void Message(string kind, string text)
    {
        litMsg.Text = "<div class=\"alert alert-" + kind + " py-2\">" + HttpUtility.HtmlEncode(text) + "</div>";
    }

    protected void btnSend_Click(object sender, EventArgs e)
    {
        string phone = txtPhone.Text.Trim(), template = txtTemplate.Text.Trim(), body = txtBody.Text.Trim();

        if (phone == "") { Message("danger", "Type the phone number."); BindAll(); return; }
        if (template == "" && body == "") { Message("danger", "Type the text to send, or a template name."); BindAll(); return; }

        WaResult r;
        if (template != "")
        {
            var ps = new List<string>();
            foreach (string line in body.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                if (line.Trim() != "") ps.Add(line.Trim());
            r = clsWhatsApp.SendTemplate(phone, template, txtLang.Text.Trim(), ps, "Test message");
        }
        else
        {
            r = clsWhatsApp.SendText(phone, body, "Test message");
        }

        if (r.Ok)
            Message(r.Status == "Test mode" ? "warning" : "success",
                    r.Status == "Test mode" ? "Test mode: nothing was sent (recorded only). Number used: " + r.Phone
                                            : "Accepted by WhatsApp for " + r.Phone + " (message id " + r.MessageId + "). Delivery can still fail later, for example when the number is not on WhatsApp.");
        else
            Message("danger", r.Error);

        BindLists(ddlTag.SelectedValue, ddlUser.SelectedValue);
        BindAll();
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
        string sel = ddlTag.SelectedValue == tag ? "" : tag;
        BindLists(sel, ddlUser.SelectedValue);
        BindAll();
    }

    protected void gvWa_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;
        var drv = (DataRowView)e.Row.DataItem;

        ((Literal)e.Row.FindControl("litTag")).Text = "<span class=\"wh-tag\">" + HttpUtility.HtmlEncode(Convert.ToString(drv["Tag"])) + "</span>";

        string type = Convert.ToString(drv["MessageType"]), tpl = Convert.ToString(drv["TemplateName"]), text = Convert.ToString(drv["BodyText"]);
        string shown = type == "template" ? "[" + tpl + "] " + text : text;
        ((Literal)e.Row.FindControl("litMessage")).Text = "<div class=\"wh-msg\" title=\"" + HttpUtility.HtmlAttributeEncode(shown) + "\">" + HttpUtility.HtmlEncode(shown) + "</div>";

        string name = Convert.ToString(drv["MemberName"]), no = Convert.ToString(drv["MemberShipNo"]);
        ((Literal)e.Row.FindControl("litMember")).Text = string.IsNullOrEmpty(name) ? "<span class=\"text-muted\">-</span>"
            : "<a href=\"" + ResolveUrl("~/Admin/MemberFeeReceipt.aspx?id=" + drv["MemberId"]) + "\">" + HttpUtility.HtmlEncode(name) + "</a><div class=\"small text-muted\">" + HttpUtility.HtmlEncode(no) + "</div>";

        string st = Convert.ToString(drv["Status"]), err = Convert.ToString(drv["ErrorMessage"]);
        ((Literal)e.Row.FindControl("litStatus")).Text = "<span class=\"wh-st " + (st == "Sent" ? "wh-ok" : st == "Failed" ? "wh-bad" : "wh-test") + "\" title=\"" +
            HttpUtility.HtmlAttributeEncode(err) + "\">" + HttpUtility.HtmlEncode(st) + "</span>" +
            (st == "Failed" && err != "" ? "<div class=\"small text-danger\" style=\"max-width:320px\">" + HttpUtility.HtmlEncode(err) + "</div>" : "");
    }

    protected void btnExcel_Click(object sender, EventArgs e)
    {
        DataTable dt = Load();
        if (dt == null) return;

        var ex = new DataTable();
        foreach (string c in new[] { "Sent On", "Tag", "Phone", "Type", "Template", "Message", "Member", "Membership No", "Sent By", "Status", "Error" }) ex.Columns.Add(c);
        foreach (DataRow r in dt.Rows)
            ex.Rows.Add(Convert.ToDateTime(r["SentOn"]).ToString("dd-MMM-yyyy HH:mm", CultureInfo.InvariantCulture), r["Tag"], r["ToPhone"], r["MessageType"], r["TemplateName"],
                        r["BodyText"], r["MemberName"], r["MemberShipNo"], r["SentByUser"], r["Status"], r["ErrorMessage"]);

        var titles = new List<string>
        {
            "WhatsApp History",
            "From " + txtFrom.Text + " to " + txtTo.Text +
                (string.IsNullOrEmpty(ddlTag.SelectedValue) ? "" : " | Tag: " + ddlTag.SelectedValue) +
                (string.IsNullOrEmpty(ddlUser.SelectedValue) ? "" : " | User: " + ddlUser.SelectedValue) +
                (string.IsNullOrEmpty(ddlStatus.SelectedValue) ? "" : " | Status: " + ddlStatus.SelectedValue)
        };
        clsExcelExport.StreamDataTable(Context, ex, "WhatsAppHistory", titles, null, true);
    }
}
