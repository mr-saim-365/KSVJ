using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class Admin_MemberGraveYardDetail : System.Web.UI.Page
{
    private const int DuesColumn = 14;

    private decimal totalDues = 0;

    private string lastGroup = null;
    private decimal groupDues = 0;
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
            LoadReport();
    }

    protected void Page_PreRender(object sender, EventArgs e)
    {
        if (gvDetail.Visible && gvDetail.Rows.Count > 0)
        {
            gvDetail.HeaderRow.TableSection = TableRowSection.TableHeader;
        }
    }

    private bool LoadReport()
    {
        var obj = new clsmembers { TransType = "21" };
        var ds = new DataSet();

        if (!obj.LoadMembersGraveYardList(ref ds))
        {
            toastrError(obj.ErrMessage);
            ShowEmptyState();
            return false;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            toastrError("No record exists.");
            ShowEmptyState();
            return false;
        }

        totalDues = 0;
        pnlEmpty.Visible = false;
        gvDetail.Visible = true;
        var view = ds.Tables[0].DefaultView;
        view.Sort = "CheckPoin, MemberName";
        gvDetail.DataSource = view;
        gvDetail.DataBind();

        lnkExcel.Visible = true;
        return true;
    }

    private void ShowEmptyState()
    {
        pnlEmpty.Visible = true;
        gvDetail.Visible = false;
        gvDetail.DataSource = null;
        gvDetail.DataBind();
    }

    protected void gvDetail_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType == DataControlRowType.DataRow)
        {
            var drv = (DataRowView)e.Row.DataItem;
            string group = Convert.ToString(drv["CheckPoin"]);
            decimal dues = ToDecimal(drv["Dues"]);
            var tbl = (Table)e.Row.Parent;

            if (group != lastGroup)
            {
                if (lastGroup != null)
                    InsertSummaryRow(tbl, e.Row, groupDues);   // close previous group

                InsertHeaderRow(tbl, e.Row, group);            // open new group
                groupDues = 0;
                lastGroup = group;
            }

            groupDues += dues;
            totalDues += dues;
        }
        else if (e.Row.RowType == DataControlRowType.Footer)
        {
            if (lastGroup != null)
                InsertSummaryRow((Table)e.Row.Parent, e.Row, groupDues); 

            if (e.Row.Cells.Count > DuesColumn)
            {
                e.Row.Cells[DuesColumn - 1].Text = "Total";
                e.Row.Cells[DuesColumn - 1].HorizontalAlign = HorizontalAlign.Right;
                e.Row.Cells[DuesColumn - 1].Font.Bold = true;

                e.Row.Cells[DuesColumn].Text = totalDues.ToString("n2");
                e.Row.Cells[DuesColumn].HorizontalAlign = HorizontalAlign.Right;
                e.Row.Cells[DuesColumn].Font.Bold = true;
            }
        }
    }

    private void InsertHeaderRow(Table tbl, GridViewRow before, string text)
    {
        int visibleCols = 0;
        foreach (TableCell c in before.Cells)
            if (c.Visible) visibleCols++;

        var row = new GridViewRow(0, 0, DataControlRowType.DataRow, DataControlRowState.Normal);
        row.Cells.Add(new TableCell
        {
            Text = "&nbsp;&nbsp;" + Server.HtmlEncode(text),
            ColumnSpan = visibleCols,
            BackColor = Color.AliceBlue,
            Font = { Bold = true }
        });
        tbl.Rows.AddAt(tbl.Rows.GetRowIndex(before), row);
    }

    private void InsertSummaryRow(Table tbl, GridViewRow before, decimal sum)
    {
        // visible cells before the Dues column
        int span = 0;
        for (int i = 0; i < DuesColumn; i++)
            if (before.Cells[i].Visible) span++;

        var row = new GridViewRow(0, 0, DataControlRowType.DataRow, DataControlRowState.Normal);
        row.BackColor = ColorTranslator.FromHtml("#EEF0F4");
        row.Font.Bold = true;

        row.Cells.Add(new TableCell
        {
            Text = "Sub Total",
            ColumnSpan = span,
            HorizontalAlign = HorizontalAlign.Right
        });
        row.Cells.Add(new TableCell
        {
            Text = sum.ToString("n2"),
            HorizontalAlign = HorizontalAlign.Right
        });
        tbl.Rows.AddAt(tbl.Rows.GetRowIndex(before), row);
    }

    protected void lnkExcel_Click(object sender, EventArgs e)
    {
        if (!LoadReport())
            return;

        var titles = new List<string>
    {
        "Member GraveYard Details",
        "Date: " + DateTime.Today.ToString("dd-MMM-yyyy")
    };


        clsExcelExport.StreamGridView(Context, gvDetail,
            "MemberGraveYardDetails-" + DateTime.Today.ToString("yyyyMMdd"), titles, true);
    }


    private void toastrError(string message)
    {
        string script = $"toastr.error('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        ScriptManager.RegisterStartupScript(this, GetType(), "toastrError_" + Guid.NewGuid(), script, true);
    }

    private static decimal ToDecimal(object value)
    {
        if (value == null || value == DBNull.Value)
            return 0;

        return decimal.TryParse(Convert.ToString(value), out decimal d) ? d : 0;
    }

}