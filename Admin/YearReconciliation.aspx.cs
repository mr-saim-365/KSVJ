using System;
using System.Data;
using System.Linq;
using System.Web.UI.WebControls;

public partial class YearReconciliationPage : ControlReportPage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsPostBack) return;

        pnlAccounts.Visible = pnlFunds.Visible = false;
        var obj = new clsControlReports();
        DataSet ds = new DataSet();
        if (!obj.Years(ref ds, CompanyId)) { Toast("error", obj.ErrMessage); return; }
        ddlYear.DataSource = ds.Tables[0];
        ddlYear.DataValueField = "FiscalYearId";
        ddlYear.DataTextField = "YearName";
        ddlYear.DataBind();

        // the newest year has no year after it yet
        if (ddlYear.Items.Count > 1) ddlYear.SelectedIndex = 1;
        Bind();
    }

    private void Bind()
    {
        int yearId;
        if (!int.TryParse(ddlYear.SelectedValue, out yearId)) return;

        var obj = new clsControlReports();
        DataSet ds = new DataSet();
        if (!obj.YearReconcile(ref ds, CompanyId, yearId)) { Toast("error", obj.ErrMessage); return; }

        DataRow info = ds.Tables[0].Rows[0];
        if ((int)info["HasNextOpening"] == 0)
        {
            pnlAccounts.Visible = pnlFunds.Visible = false;
            litResult.Text = Alert("warning", "No opening balances are entered for the year after " + ddlYear.SelectedItem.Text + ", so there is nothing to compare.");
            return;
        }

        DataRow[] accounts = ds.Tables[1].Select();
        var wrong = accounts.Where(r => Math.Abs((decimal)r["Difference"]) > 1).ToList();
        decimal funds = ds.Tables[2].Select().Sum(r => (decimal)r["Difference"]);
        bool fundsOk = Math.Abs(funds) <= 1;

        litResult.Text =
            Alert(wrong.Count == 0 ? "success" : "danger", wrong.Count == 0
                ? "All " + accounts.Length + " asset, liability and capital accounts agree."
                : wrong.Count + " of " + accounts.Length + " asset, liability and capital accounts do not agree.") +
            Alert(fundsOk ? "success" : "danger", fundsOk
                ? "Funds, income and expenses agree in total."
                : "Funds, income and expenses differ in total by " + funds.ToString("N2") + ".");

        var shown = chkAll.Checked ? accounts.ToList() : wrong;
        gvAccounts.DataSource = shown.Count > 0 ? shown.CopyToDataTable() : ds.Tables[1].Clone();
        gvAccounts.DataBind();
        gvFunds.DataSource = ds.Tables[2];
        gvFunds.DataBind();
        foreach (GridView grid in new[] { gvAccounts, gvFunds })
            if (grid.HeaderRow != null) grid.HeaderRow.TableSection = TableRowSection.TableHeader;
        pnlAccounts.Visible = pnlFunds.Visible = true;
    }

    private string Alert(string kind, string text)
    {
        return "<div class=\"alert alert-" + kind + "\">" + Server.HtmlEncode(text) + "</div>";
    }

    protected void btnRun_Click(object sender, EventArgs e)
    {
        Bind();
    }
}
