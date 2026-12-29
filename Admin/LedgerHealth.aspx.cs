using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web.UI.WebControls;

public partial class LedgerHealthPage : ControlReportPage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack) Bind();
    }

    private static DateTime? Date(TextBox box)
    {
        DateTime d;
        return DateTime.TryParseExact(box.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : (DateTime?)null;
    }

    private void Bind()
    {
        var obj = new clsControlReports();
        DataSet ds = new DataSet();
        if (!obj.LedgerHealth(ref ds, CompanyId, Date(txtFrom), Date(txtTo))) { Toast("error", obj.ErrMessage); return; }

        rptChecks.DataSource = ds.Tables[0];
        rptChecks.DataBind();

        DataRow check = ds.Tables[0].Select().FirstOrDefault(r => (string)r["Code"] == hfCode.Value);
        pnlDetail.Visible = check != null && (int)check["Issues"] > 0;
        if (!pnlDetail.Visible) return;

        var rows = ds.Tables[1].Select().Where(r => (string)r["Code"] == hfCode.Value).ToList();
        litDetail.Text = Server.HtmlEncode((string)check["CheckTitle"]) + (rows.Count > 500 ? " (first 500 of " + rows.Count.ToString("N0") + ")" : "");
        rptDetail.DataSource = rows.Take(500).CopyToDataTable();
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
