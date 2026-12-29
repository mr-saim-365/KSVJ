using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web.UI.WebControls;

public partial class FSHealthPage : ControlReportPage
{
    private const string Iso = "yyyy-MM-dd";

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsPostBack) return;

        // the active fiscal year, up to today
        var obj = new clsControlReports();
        DataSet ds = new DataSet();
        DateTime from = new DateTime(DateTime.Today.Month >= 7 ? DateTime.Today.Year : DateTime.Today.Year - 1, 7, 1);
        if (obj.Years(ref ds, CompanyId))
        {
            DataRow active = ds.Tables[0].Select().FirstOrDefault(r => Convert.ToBoolean(r["Active"]));
            if (active != null) from = Convert.ToDateTime(active["StartDate"]);
        }
        txtFrom.Text = from.ToString(Iso, CultureInfo.InvariantCulture);
        txtTo.Text = DateTime.Today.ToString(Iso, CultureInfo.InvariantCulture);
        Bind();
    }

    private void Bind()
    {
        DateTime from, to;
        if (!DateTime.TryParseExact(txtFrom.Text, Iso, CultureInfo.InvariantCulture, DateTimeStyles.None, out from) ||
            !DateTime.TryParseExact(txtTo.Text, Iso, CultureInfo.InvariantCulture, DateTimeStyles.None, out to) || to < from)
        {
            Toast("error", "Choose a From and To date.");
            return;
        }

        var obj = new clsControlReports();
        DataSet ds = new DataSet();
        if (!obj.FSHealth(ref ds, CompanyId, from, to)) { Toast("error", obj.ErrMessage); return; }

        DataRow t = ds.Tables[0].Rows[0];
        litAssets.Text = Convert.ToDecimal(t["Assets"]).ToString("N0");
        litLiabilities.Text = Convert.ToDecimal(t["Liabilities"]).ToString("N0");
        litFunds.Text = Convert.ToDecimal(t["Funds"]).ToString("N0");
        litExpenses.Text = Convert.ToDecimal(t["Expenses"]).ToString("N0");
        litSurplus.Text = Convert.ToDecimal(t["Surplus"]).ToString("N0");

        rptChecks.DataSource = ds.Tables[1];
        rptChecks.DataBind();

        DataRow check = ds.Tables[1].Select().FirstOrDefault(r => (string)r["Code"] == hfCode.Value);
        var rows = ds.Tables[2].Select().Where(r => (string)r["Code"] == hfCode.Value).ToList();
        pnlDetail.Visible = check != null && rows.Count > 0;
        if (!pnlDetail.Visible) return;

        litDetail.Text = Server.HtmlEncode((string)check["CheckTitle"]);
        rptDetail.DataSource = rows.CopyToDataTable();
        rptDetail.DataBind();
    }

    protected void btnRun_Click(object sender, EventArgs e)
    {
        hfCode.Value = "";
        Bind();
    }

    protected void rptChecks_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        hfCode.Value = Convert.ToString(e.CommandArgument);
        Bind();
    }
}
