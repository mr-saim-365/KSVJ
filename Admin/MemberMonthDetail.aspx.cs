using System;
using System.Data;
using System.Globalization;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

// Month Update (Setup -> Member -> Month Update): the months of Month_Detail with the members charged in each, a button to add the
// missing months, a button to create the monthly fee now, and the generation log. Page -> clsMonthDetail -> stored procedures.
public partial class Admin_MemberMonthDetail : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            txtUpTo.Text = DateTime.Today.ToString("dd-MM-yyyy");
            BindAll();
        }
    }

    protected void Page_PreRender(object sender, EventArgs e)
    {
        if (gvMonths.Rows.Count > 0) gvMonths.HeaderRow.TableSection = TableRowSection.TableHeader;
        if (gvLog.Rows.Count > 0) gvLog.HeaderRow.TableSection = TableRowSection.TableHeader;
    }

    private void BindAll()
    {
        var obj = new clsMonthDetail { CompanyId = CurrentCompanyId };
        var ds = new DataSet();

        int months;
        if (!int.TryParse(ddlShow.SelectedValue, out months)) months = 36;

        if (obj.LoadMonths(ref ds, months) && ds.Tables.Count > 0)
        {
            gvMonths.DataSource = ds.Tables[0];
        }
        else
        {
            gvMonths.DataSource = null;
            Message("danger", obj.ErrMessage);
        }
        gvMonths.DataBind();

        var dl = new DataSet();
        if (obj.LoadLog(ref dl, 50) && dl.Tables.Count > 0)
            gvLog.DataSource = dl.Tables[0];
        else
            gvLog.DataSource = null;
        gvLog.DataBind();
    }

    private void Message(string kind, string text)
    {
        litMsg.Text = "<div class=\"alert alert-" + kind + " py-2\">" + HttpUtility.HtmlEncode(text) + "</div>";
    }

    protected void ddlShow_SelectedIndexChanged(object sender, EventArgs e)
    {
        BindAll();
    }

    protected void btnAddMonths_Click(object sender, EventArgs e)
    {
        DateTime upTo;
        if (!DateTime.TryParseExact(txtUpTo.Text.Trim(), "dd-MM-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out upTo))
        {
            Message("danger", "Enter the date as dd-MM-yyyy.");
            BindAll();
            return;
        }

        if (upTo > DateTime.Today.AddYears(2))
        {
            Message("danger", "Months can be added up to two years from today.");
            BindAll();
            return;
        }

        var obj = new clsMonthDetail { CompanyId = CurrentCompanyId };

        if (obj.EnsureMonths(upTo))
            Message("success", "Months are up to date until " + upTo.ToString("MMM-yyyy", CultureInfo.InvariantCulture) + ". The months added (if any) are in the log below.");
        else
            Message("danger", string.IsNullOrEmpty(obj.ErrMessage) ? "Could not add the months." : obj.ErrMessage);

        BindAll();
    }

    protected void btnRunFee_Click(object sender, EventArgs e)
    {
        var obj = new clsMonthDetail { CompanyId = CurrentCompanyId };

        if (obj.RunMonthlyFee())
            Message("success", "Monthly fee checked. Months created now are in the log below (nothing is logged when every month is already generated).");
        else
            Message("danger", string.IsNullOrEmpty(obj.ErrMessage) ? "The monthly fee could not be created." : obj.ErrMessage + " (see the log below)");

        BindAll();
    }

    private static string Tag(string css, string text)
    {
        return "<span class=\"mu-tag " + css + "\">" + HttpUtility.HtmlEncode(text) + "</span>";
    }

    protected void gvMonths_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;

        var drv = (DataRowView)e.Row.DataItem;
        string st = Convert.ToString(drv["FeeStatus"]);
        var lit = (Literal)e.Row.FindControl("litStatus");
        lit.Text = Tag(st == "Generated" ? "mu-ok" : st == "Not started" ? "mu-soon" : "mu-no", st);
    }

    protected void gvLog_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;

        var drv = (DataRowView)e.Row.DataItem;
        string st = Convert.ToString(drv["Status"]);
        var lit = (Literal)e.Row.FindControl("litLogStatus");
        lit.Text = Tag(st == "created" || st == "month added" ? "mu-ok" : "mu-bad", st);
    }
}
