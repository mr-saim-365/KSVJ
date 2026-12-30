// ════════════════════════════════════════════════════════════════
//  GridPager.cs  —  App_Code/GridPager.cs
//
//  Generic, reusable paging + sorting for ANY GridView.
//  Uses AppSession.GridPageSize (default 25) unless you pass a size.
//
//  Web Forms needs the source data re-bound on every page/sort change,
//  so GridPager caches the bound DataTable in Session keyed per page +
//  GridView. Trade-off: avoid for very large result sets in Session —
//  page those at the SQL level instead. For typical admin grids this
//  is the simplest reliable pattern.
//
//  ── USAGE ─────────────────────────────────────────────────────────
//  In markup:
//    <asp:GridView ID="gvList" runat="server" AutoGenerateColumns="true"
//        AllowPaging="true" AllowSorting="true"
//        OnPageIndexChanging="gvList_PageIndexChanging"
//        OnSorting="gvList_Sorting" />
//
//  In code-behind (your _sel returns a DataSet/DataTable):
//    void LoadGrid() {
//        DataSet ds = null;
//        var obj = new clsCompanyApprovalDepartments { CompanyId = 2 };
//        if (obj.LoadAllRecords(ref ds))
//            GridPager.Bind(gvList, ds);          // first bind
//        else
//            GridPager.BindEmpty(gvList);         // shows empty row
//    }
//    protected void gvList_PageIndexChanging(object s, GridViewPageEventArgs e)
//        => GridPager.ChangePage(gvList, e);
//    protected void gvList_Sorting(object s, GridViewSortEventArgs e)
//        => GridPager.Sort(gvList, e);
//
//  Call GridPager.Clear(gvList) after an insert/update/delete so the
//  next LoadGrid() rebuilds from fresh data.
// ════════════════════════════════════════════════════════════════
using System;
using System.Data;
using System.Web;
using System.Web.UI.WebControls;

public static class GridPager
{
    // ── First bind from various sources ──────────────────────────
    public static void Bind(GridView gv, DataTable data, int? pageSize = null)
    {
        if (data == null) data = new DataTable();

        gv.AllowPaging = true;
        gv.PageSize    = pageSize ?? AppSession.GridPageSize;
        gv.PageIndex   = 0;

        Store(gv, data);
        ClearSort(gv);

        gv.DataSource = data;
        gv.DataBind();
    }

    public static void Bind(GridView gv, DataSet ds, int? pageSize = null)
        => Bind(gv, (ds != null && ds.Tables.Count > 0) ? ds.Tables[0] : new DataTable(), pageSize);

    public static void Bind(GridView gv, DataView dv, int? pageSize = null)
        => Bind(gv, dv != null ? dv.ToTable() : new DataTable(), pageSize);

    // Shows the GridView's EmptyDataText (bind a single empty row)
    public static void BindEmpty(GridView gv)
        => Bind(gv, new DataTable());

    // ── Page change ──────────────────────────────────────────────
    public static void ChangePage(GridView gv, GridViewPageEventArgs e)
    {
        var data = Retrieve(gv);
        if (data == null) return;
        gv.PageIndex  = e.NewPageIndex;
        gv.DataSource = data;
        gv.DataBind();
    }

    // ── Sorting (toggles ASC/DESC per column) ────────────────────
    public static void Sort(GridView gv, GridViewSortEventArgs e)
    {
        var data = Retrieve(gv);
        if (data == null) return;

        string dir = NextDirection(gv, e.SortExpression);
        data.DefaultView.Sort = e.SortExpression + " " + dir;
        DataTable sorted = data.DefaultView.ToTable();

        Store(gv, sorted);
        gv.PageIndex  = 0;            // jump back to first page after sort
        gv.DataSource = sorted;
        gv.DataBind();
    }

    // ── Change page size at runtime (e.g. a "rows per page" dropdown) ──
    public static void SetPageSize(GridView gv, int pageSize)
    {
        var data = Retrieve(gv);
        gv.PageSize  = pageSize <= 0 ? AppSession.GridPageSize : pageSize;
        gv.PageIndex = 0;
        if (data != null) { gv.DataSource = data; gv.DataBind(); }
    }

    // Drop the cached data — call after insert/update/delete
    public static void Clear(GridView gv)
    {
        var s = HttpContext.Current.Session;
        s.Remove(DataKey(gv));
        s.Remove(SortKey(gv));
    }

    // ════════════════════════════════════════════════════════════════
    //  Internal state (per page-type + GridView id)
    // ════════════════════════════════════════════════════════════════
    private static string DataKey(GridView gv)
        => "GridPager_DATA_" + gv.Page.GetType().FullName + "_" + gv.UniqueID;

    private static string SortKey(GridView gv)
        => "GridPager_SORT_" + gv.Page.GetType().FullName + "_" + gv.UniqueID;

    private static void Store(GridView gv, DataTable d)
        => HttpContext.Current.Session[DataKey(gv)] = d;

    private static DataTable Retrieve(GridView gv)
        => HttpContext.Current.Session[DataKey(gv)] as DataTable;

    private static void ClearSort(GridView gv)
        => HttpContext.Current.Session.Remove(SortKey(gv));

    // Toggles direction for the same column, ASC for a new column
    private static string NextDirection(GridView gv, string sortExpression)
    {
        var s = HttpContext.Current.Session;
        string prev = s[SortKey(gv)] as string;   // "col|DIR"
        string dir = "ASC";

        if (!string.IsNullOrEmpty(prev))
        {
            string[] parts = prev.Split('|');
            if (parts.Length == 2 && parts[0] == sortExpression)
                dir = parts[1] == "ASC" ? "DESC" : "ASC";
        }

        s[SortKey(gv)] = sortExpression + "|" + dir;
        return dir;
    }
}
