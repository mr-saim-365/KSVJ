using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Web;
using System.Web.UI.WebControls;

// Chart of Account: the accounts indented by level (colour per level) with edit / add below / print / ledger / delete.
// A transaction account cannot get an account under it (no "add" for it). Excel and print of the list.
// Opening balances (Excel) belong to the working fiscal year (Setup -> Working Fiscal Year).
// Page -> clsChartOfAccount -> Account_Master1_Coa_List / _Save / _Delete.
public partial class Admin_ChartOfAccount : System.Web.UI.Page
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

        FiscalYearSession.EnsureSet(Session);

        if (!IsPostBack)
        {
            string added = Request.QueryString["added"], updated = Request.QueryString["updated"];

            if (!string.IsNullOrEmpty(added))
                Message("success", "Account " + added + " added.");
            else if (!string.IsNullOrEmpty(updated))
                Message("success", "Account " + updated + " updated.");

            if (!string.IsNullOrEmpty(Request.QueryString["q"]))
                txtSearch.Text = Request.QueryString["q"];

            Bind();
        }
    }

    private void Message(string kind, string text)
    {
        litMsg.Text = "<div class=\"alert alert-" + kind + " py-2\">" + HttpUtility.HtmlEncode(text) + "</div>";
    }

    private DataTable LoadAccounts()
    {
        var obj = new clsChartOfAccount
        {
            CompanyId = CurrentCompanyId,
            FiscalYearId = Convert.ToString(Session["ActiveFYID"]),
            SearchText = txtSearch.Text.Trim(),
            Kind = ddlKind.SelectedValue,
            Active = ddlActive.SelectedValue
        };

        var ds = new DataSet();

        if (!obj.LoadAccounts(ref ds) || ds.Tables.Count == 0)
        {
            Message("danger", obj.ErrMessage);
            return null;
        }

        return ds.Tables[0];
    }

    private void Bind()
    {
        DataTable dt = LoadAccounts();

        if (dt == null)
            return;

        rptChart.DataSource = dt;
        rptChart.DataBind();
        litEmpty.Text = dt.Rows.Count == 0 ? "<div class=\"text-muted p-3\">No accounts found.</div>" : "";

        int heads = 0;
        foreach (DataRow r in dt.Rows)
            if (Convert.ToString(r["AccountKind"]) == "Head") heads++;

        litCount.Text = dt.Rows.Count + " accounts (" + heads + " group, " + (dt.Rows.Count - heads) + " transaction).";
    }

    // ---- helpers used by the page template ----

    private static int LevelOf(object item)
    {
        DataRowView r = (DataRowView)item;
        return Convert.ToInt32(r["AccountLevel"]);
    }

    protected string LevelClass(object item)
    {
        DataRowView r = (DataRowView)item;
        bool head = Convert.ToString(r["AccountKind"]) == "Head";
        return head ? "lv" + Math.Min(LevelOf(item), 5) : "coa-txn";
    }

    protected string Indent(object item)
    {
        return (10 + (LevelOf(item) - 1) * 16).ToString(CultureInfo.InvariantCulture);
    }

    // a group gets an "add below" icon, a transaction account does not (nothing can go under it)
    protected string AddIcon(object item)
    {
        DataRowView r = (DataRowView)item;

        if (Convert.ToString(r["AccountKind"]) == "Head")
            return "<a href=\"ChartOfAccountManage.aspx?parent=" + HttpUtility.UrlEncode(Convert.ToString(r["AccountID"])) + "\" title=\"Add an account below\"><i class=\"fa-regular fa-square-plus\"></i></a>";

        return "<a class=\"off\" title=\"A transaction account cannot have accounts under it\" onclick=\"return false;\"><i class=\"fa-regular fa-square-plus\"></i></a>";
    }

    // a transaction account -> its ledger, a group -> the account summary of everything under it
    protected string ReportUrl(object item, bool print)
    {
        DataRowView r = (DataRowView)item;
        string id = HttpUtility.UrlEncode(Convert.ToString(r["AccountID"]));
        string page = Convert.ToString(r["AccountKind"]) == "Head" ? "AccountSummary.aspx" : "AccountsLedger.aspx";

        return page + "?acc=" + id + (print ? "&print=1" : "");
    }

    protected void btnShow_Click(object sender, EventArgs e)
    {
        Bind();
    }

    protected void rptChart_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        if (e.CommandName != "del")
            return;

        var obj = new clsChartOfAccount { CompanyId = CurrentCompanyId, AccountId = Convert.ToString(e.CommandArgument) };

        if (obj.DeleteAccount())
            Message("success", "Account " + obj.AccountId + " deleted.");
        else
            Message("danger", obj.ResultMessage);

        Bind();
    }

    protected void btnExcel_Click(object sender, EventArgs e)
    {
        DataTable dt = LoadAccounts();

        if (dt == null)
            return;

        var ex = new DataTable("ChartOfAccount");
        foreach (string c in new[] { "Account Id", "Account Title", "Type", "Kind", "Nature", "Status" })
            ex.Columns.Add(c, typeof(string));
        ex.Columns.Add("Opening Debit", typeof(decimal));
        ex.Columns.Add("Opening Credit", typeof(decimal));

        foreach (DataRow r in dt.Rows)
        {
            bool head = Convert.ToString(r["AccountKind"]) == "Head";
            int level = Convert.ToInt32(r["AccountLevel"]);

            ex.Rows.Add(
                Convert.ToString(r["AccountID"]),
                new string(' ', (level - 1) * 2) + Convert.ToString(r["AccountTitle"]),
                Convert.ToString(r["AccountType"]),
                Convert.ToString(r["AccountKind"]),
                Convert.ToString(r["Nature"]),
                Convert.ToString(r["IsActive"]) == "N" ? "Inactive" : "Active",
                head || r["Debit"] == DBNull.Value ? 0m : Convert.ToDecimal(r["Debit"]),
                head || r["Credit"] == DBNull.Value ? 0m : Convert.ToDecimal(r["Credit"]));
        }

        var titles = new List<string> { "Chart of Account", "Opening balances: " + Convert.ToString(Session["FYName"]) };
        clsExcelExport.StreamDataTable(Context, ex, "ChartOfAccount", titles);
    }
}
