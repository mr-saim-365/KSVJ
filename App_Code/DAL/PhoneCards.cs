using System;
using System.Web.UI.WebControls;

// Phone "card rows" for a GridView (Styles/site.css, class mc-cards): call Row() from RowDataBound, AFTER the cells got their final text.
// On a phone every row becomes a small card of "LABEL  value" lines; the header row is hidden. Desktop, print and PDF are unchanged.
//   1 the GridView gets CssClass "... mc-cards"
//   2 RowDataBound:  PhoneCards.Row(gvX, e, "Narration");     // the columns whose header text is listed show a long text (label above the text)
// A column with the header "Actions" is the buttons cell: no label. A cell without a value is not shown.
public static class PhoneCards
{
    // the text of a cell (a bound value is a literal control inside the cell); a real control (button, link, image ...) counts as "has a value"
    private static string PlainText(TableCell td)
    {
        if (td.Controls.Count == 0)
            return td.Text ?? "";

        var sb = new System.Text.StringBuilder();

        foreach (System.Web.UI.Control c in td.Controls)
        {
            var lit = c as System.Web.UI.LiteralControl;
            var bound = c as System.Web.UI.DataBoundLiteralControl;

            if (lit != null) sb.Append(lit.Text);
            else if (bound != null) sb.Append(bound.Text);
            else return "x";
        }

        return sb.ToString();
    }

    public static void Row(GridView gv, GridViewRowEventArgs e, params string[] fullColumns)
    {
        switch (e.Row.RowType)
        {
            case DataControlRowType.Header:
                e.Row.CssClass = (e.Row.CssClass + " mc-head").Trim();
                return;

            case DataControlRowType.Pager:
                e.Row.CssClass = (e.Row.CssClass + " mc-skip").Trim();
                return;

            case DataControlRowType.DataRow:
                break;

            case DataControlRowType.Footer:
                e.Row.CssClass = (e.Row.CssClass + " mc-total").Trim();      // the totals: a darker card
                break;

            default:
                return;
        }

        for (int i = 0; i < e.Row.Cells.Count && i < gv.Columns.Count; i++)
        {
            string head = gv.Columns[i].HeaderText ?? "";
            TableCell td = e.Row.Cells[i];

            td.Attributes["data-label"] = head;

            // an empty value is not shown (no label without a value)
            if (string.IsNullOrWhiteSpace(PlainText(td).Replace("&nbsp;", "")))
                td.CssClass = (td.CssClass + " mc-empty").Trim();

            if (head.Equals("Actions", StringComparison.OrdinalIgnoreCase))
                td.CssClass = (td.CssClass + " mc-acts").Trim();
            else if (Array.Exists(fullColumns, c => c.Equals(head, StringComparison.OrdinalIgnoreCase)))
                td.CssClass = (td.CssClass + " mc-full").Trim();
        }
    }
}
