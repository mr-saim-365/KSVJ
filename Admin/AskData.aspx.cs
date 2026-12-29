using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text;
using System.Web;

// Ask Your Data: a question in plain language -> one read-only query on the vAI_* views (clsAskAI) -> table, Excel, optional summary.
// SQL : SQL\ask_ai.sql      Settings: Anthropic_ApiKey (or environment variable ANTHROPIC_API_KEY), see clsAskAI.cs
public partial class Admin_AskData : System.Web.UI.Page
{
    private static readonly CultureInfo inv = CultureInfo.InvariantCulture;

    private bool IsMember => !string.IsNullOrEmpty(Session["MemberId"]?.ToString()) && Session["MemberId"].ToString() != "0";
    private string UserNameText => !string.IsNullOrEmpty(AppSession.UserName) ? AppSession.UserName : Convert.ToString(Session["UserId"]);
    private string Co => Convert.ToString(Session["CompanyId"]);

    private static string H(string s) { return HttpUtility.HtmlEncode(s); }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsMember)
        {
            Response.Redirect("Dashboard.aspx");
            return;
        }

        if (!IsPostBack)
        {
            Session["AskAI_Table"] = null;
            Session["AskAI_Question"] = null;
        }
        ShowSetup();
        ShowUsage();
    }

    private void ShowSetup()
    {
        if (clsAskAI.ApiKey() == "")
            litSetup.Text = "<div class='aq-note warn'><b>The AI key is not set up yet.</b> Ask your administrator to add <code>Anthropic_ApiKey</code> to <code>Web.config</code> on the server " +
                            "and run <code>SQL\\ask_ai.sql</code> on the database. Questions will work as soon as both are done.</div>";
    }

    private void ShowUsage()
    {
        try
        {
            var o = new clsAskAI();
            int n = o.QuestionsToday(UserNameText);
            litUsage.Text = "<span>Your questions today: " + n + " of " + clsAskAI.DailyLimit() + "</span>";
            if (clsAskAI.MonthlyLimit() > 0)
                litUsage.Text += "<span>AI calls this month (everyone): " + o.CallsThisMonth() + " of " + clsAskAI.MonthlyLimit() + "</span>";
        }
        catch { }
    }

    protected void lnkNew_Click(object sender, EventArgs e)
    {
        hfPrevQ.Value = ""; hfPrevSql.Value = "";
        txtQ.Text = "";
        pnlResult.Visible = false;
        litMsg.Text = "";
        Session["AskAI_Table"] = null;
    }

    protected void btnAsk_Click(object sender, EventArgs e)
    {
        litMsg.Text = ""; litSummary.Text = "";
        string q = txtQ.Text.Trim();
        if (q == "")
        {
            litMsg.Text = "<div class='aq-note info'>Please type a question first.</div>";
            pnlResult.Visible = false;
            return;
        }

        var o = new clsAskAI();
        string pq = "", ps = "";
        if (chkFollow.Checked) { pq = hfPrevQ.Value; ps = hfPrevSql.Value; }
        AskResult res = o.Ask(Co, UserNameText, q, pq, ps);

        if (!res.Ok)
        {
            litMsg.Text = "<div class='aq-note bad'>" + H(res.Message) + "</div>";
            pnlResult.Visible = false;
            ShowUsage();
            return;
        }

        hfPrevQ.Value = q; hfPrevSql.Value = res.Sql;
        Session["AskAI_Table"] = res.Table;
        Session["AskAI_Question"] = q;
        Session["AskAI_Title"] = res.Title;

        litTitle.Text = H(res.Title != "" ? res.Title : q);
        litExplain.Text = H(res.Explanation);
        litAssume.Text = string.IsNullOrWhiteSpace(res.Assumptions) ? "" : "<div class='aq-assume'><b>Assumed:</b> " + H(res.Assumptions) + "</div>";
        int tok = res.InputTokens + res.OutputTokens;
        litMeta.Text = res.Table.Rows.Count.ToString("N0", inv) + " row" + (res.Table.Rows.Count == 1 ? "" : "s") +
                       (res.Truncated ? " (showing the first " + clsAskAI.MAX_ROWS + " - ask for a narrower question to see the rest)" : "") +
                       " &middot; " + (res.Ms / 1000.0).ToString("0.0", inv) + " s" +
                       (tok > 0 ? " &middot; " + tok.ToString("N0", inv) + " AI tokens" : "");
        litTable.Text = TableHtml(res.Table);
        litSql.Text = H(res.Sql);
        pnlResult.Visible = true;
        ShowUsage();
    }

    protected void btnSummarise_Click(object sender, EventArgs e)
    {
        litMsg.Text = "";
        var dt = Session["AskAI_Table"] as DataTable;
        if (dt == null)
        {
            litMsg.Text = "<div class='aq-note info'>Ask a question first.</div>";
            return;
        }
        RedrawResult(dt);
        var o = new clsAskAI();
        string text, err;
        if (o.Summarise(Co, UserNameText, Convert.ToString(Session["AskAI_Question"]), dt, out text, out err))
        {
            var sb = new StringBuilder("<div class='aq-sum'><b>Summary</b> <span class='aq-sub'>(written by the AI from the first " + Math.Min(40, dt.Rows.Count) + " rows)</span><ul>");
            foreach (string line in text.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string t = line.Trim();
                if (t.StartsWith("- ") || t.StartsWith("* ")) t = t.Substring(2);
                if (t != "") sb.Append("<li>").Append(H(t)).Append("</li>");
            }
            sb.Append("</ul></div>");
            litSummary.Text = sb.ToString();
        }
        else
        {
            litSummary.Text = "<div class='aq-note bad'>" + H(err) + "</div>";
        }
    }

    protected void lnkExcel_Click(object sender, EventArgs e)
    {
        var dt = Session["AskAI_Table"] as DataTable;
        if (dt == null) return;
        var titles = new List<string>
        {
            Convert.ToString(Session["AskAI_Title"]),
            "Question: " + Convert.ToString(Session["AskAI_Question"]),
            "Asked " + DateTime.Now.ToString("dd-MMM-yyyy HH:mm", inv) + " - " + AppSession.CompanyName
        };
        clsExcelExport.StreamDataTable(Context, dt, "AskData_" + DateTime.Now.ToString("yyyyMMdd_HHmm"), titles);
    }

    // after a postback that does not ask a new question, put the earlier answer back on the page
    private void RedrawResult(DataTable dt)
    {
        litTitle.Text = H(Convert.ToString(Session["AskAI_Title"]));
        litExplain.Text = "";
        litMeta.Text = dt.Rows.Count.ToString("N0", inv) + " row" + (dt.Rows.Count == 1 ? "" : "s");
        litTable.Text = TableHtml(dt);
        litSql.Text = H(hfPrevSql.Value);
        pnlResult.Visible = true;
    }

    private static bool IsNumberType(Type t)
    {
        return t == typeof(decimal) || t == typeof(double) || t == typeof(float) || t == typeof(int) || t == typeof(long) || t == typeof(short) || t == typeof(byte);
    }

    private string TableHtml(DataTable dt)
    {
        if (dt.Rows.Count == 0) return "<div class='aq-note info'>Nothing matches this question.</div>";
        // a column is treated as numbers when every value in it is a number
        var numeric = new bool[dt.Columns.Count];
        for (int c = 0; c < dt.Columns.Count; c++)
        {
            bool anyVal = false, allNum = true;
            foreach (DataRow r in dt.Rows)
            {
                if (r[c] == DBNull.Value) continue;
                anyVal = true;
                if (!IsNumberType(r[c].GetType())) { allNum = false; break; }
            }
            numeric[c] = anyVal && allNum;
        }
        var sb = new StringBuilder("<div class='aq-scroll'><table class='aq-tbl'><thead><tr>");
        for (int c = 0; c < dt.Columns.Count; c++)
            sb.Append("<th").Append(numeric[c] ? " class='n'" : "").Append(">").Append(H(dt.Columns[c].ColumnName)).Append("</th>");
        sb.Append("</tr></thead><tbody>");
        foreach (DataRow r in dt.Rows)
        {
            sb.Append("<tr>");
            for (int c = 0; c < dt.Columns.Count; c++)
                sb.Append("<td").Append(numeric[c] ? " class='n'" : "").Append(">").Append(H(CellText(r[c]))).Append("</td>");
            sb.Append("</tr>");
        }
        sb.Append("</tbody></table></div>");
        return sb.ToString();
    }

    private static string CellText(object v)
    {
        if (v == null || v == DBNull.Value) return "";
        if (v is DateTime)
        {
            var d = (DateTime)v;
            return d.TimeOfDay.Ticks == 0 ? d.ToString("dd-MMM-yy", inv) : d.ToString("dd-MMM-yy HH:mm", inv);
        }
        if (v is decimal || v is double || v is float)
        {
            decimal d = Convert.ToDecimal(v, inv);
            return d == Math.Floor(d) ? d.ToString("#,##0", inv) : d.ToString("#,##0.00", inv);
        }
        if (v is int || v is long || v is short || v is byte) return Convert.ToInt64(v).ToString("#,##0", inv);
        if (v is bool) return (bool)v ? "Yes" : "No";
        return Convert.ToString(v, inv);
    }
}
